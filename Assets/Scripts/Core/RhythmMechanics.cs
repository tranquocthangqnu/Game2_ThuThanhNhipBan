using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public enum BeatNoteKind
    {
        Normal = 0,
        Forbidden = 1,
        HoldStart = 2,
        HoldRelease = 3,
        Parry = 4,
        LastStandGold = 5
    }

    public enum LastStandOutcome
    {
        None = 0,
        Success = 1,
        Failed = 2
    }

    /// <summary>
    /// Deterministic per-cycle scheduler for Forbidden, Hold-Release, Parry, and Last Stand beats.
    /// Guarantees no overlapping conflicting special beats and at least 1 buffer beat after Hold release.
    /// </summary>
    public class RhythmBeatScheduler
    {
        private readonly Dictionary<int, BeatNoteKind> _notes = new Dictionary<int, BeatNoteKind>();
        private readonly HashSet<int> _resolved = new HashSet<int>();
        private readonly List<int> _expiredScratch = new List<int>(8);
        private int _lastForbiddenCycle = -100;
        private int _lastHoldEndCycle = -100;
        private int _activeParryCycle = -1;
        private bool _holdingActive;
        private int _holdStartCycle = -1;
        private int _holdReleaseCycle = -1;

        public bool IsHolding => _holdingActive;
        public int ActiveParryCycle => _activeParryCycle;

        public void Reset()
        {
            _notes.Clear();
            _resolved.Clear();
            _lastForbiddenCycle = -100;
            _lastHoldEndCycle = -100;
            _activeParryCycle = -1;
            _holdingActive = false;
            _holdStartCycle = -1;
            _holdReleaseCycle = -1;
        }

        public BeatNoteKind GetNoteKind(int cycleIndex)
        {
            return _notes.TryGetValue(cycleIndex, out var k) ? k : BeatNoteKind.Normal;
        }

        public bool IsResolved(int cycleIndex) => _resolved.Contains(cycleIndex);
        public void MarkResolved(int cycleIndex)
        {
            _resolved.Add(cycleIndex);
            if (cycleIndex == _activeParryCycle) _activeParryCycle = -1;
        }

        public void ForceNote(int cycleIndex, BeatNoteKind kind)
        {
            _notes[cycleIndex] = kind;
            _resolved.Remove(cycleIndex);
            if (kind == BeatNoteKind.Parry) _activeParryCycle = cycleIndex;
            else if (kind == BeatNoteKind.HoldStart) { _holdStartCycle = cycleIndex; _holdReleaseCycle = cycleIndex + 2; _notes[_holdReleaseCycle] = BeatNoteKind.HoldRelease; }
        }

        /// <summary>
        /// Ensures upcoming beats have sparse, non-overlapping special notes based on wave rules.
        /// Wave 1: Normal only. Wave 2+: Forbidden (sparse). Wave 3+: Hold-Release (2-beat + 1 buffer beat).
        /// </summary>
        public void EnsurePlanned(int currentWaveIndex, int fromCycle, int lookAhead = 6)
        {
            for (int c = fromCycle; c <= fromCycle + lookAhead; c++)
            {
                if (c < 2 || _notes.ContainsKey(c)) continue;
                if (c == _lastHoldEndCycle + 1) continue; // Guaranteed 1-beat buffer after HoldRelease

                // Wave 3+: Hold-Release every ~14 cycles
                if (currentWaveIndex >= 2 && c >= _lastHoldEndCycle + 13 && c >= _lastForbiddenCycle + 3 && !_notes.ContainsKey(c + 1) && !_notes.ContainsKey(c + 2) && !_notes.ContainsKey(c + 3))
                {
                    _notes[c] = BeatNoteKind.HoldStart;
                    _notes[c + 2] = BeatNoteKind.HoldRelease;
                    _lastHoldEndCycle = c + 2;
                    continue;
                }

                // Wave 2+: Forbidden beat at low density (every ~11 cycles, never adjacent)
                if (currentWaveIndex >= 1 && c >= _lastForbiddenCycle + 10 && c >= _lastHoldEndCycle + 3 && GetNoteKind(c - 1) == BeatNoteKind.Normal && GetNoteKind(c + 1) == BeatNoteKind.Normal)
                {
                    _notes[c] = BeatNoteKind.Forbidden;
                    _lastForbiddenCycle = c;
                }
            }
        }

        public bool ScheduleParryOnNextFreeBeat(int minCycle, out int assignedCycle)
        {
            assignedCycle = -1;
            if (_activeParryCycle >= minCycle)
            {
                assignedCycle = _activeParryCycle;
                return false; // Already have one active parry; avoid clutter
            }

            for (int c = minCycle; c <= minCycle + 3; c++)
            {
                var k = GetNoteKind(c);
                if (k != BeatNoteKind.LastStandGold)
                {
                    if (k == BeatNoteKind.HoldStart && _notes.TryGetValue(c + 2, out var rel) && rel == BeatNoteKind.HoldRelease)
                        _notes.Remove(c + 2);
                    _notes[c] = BeatNoteKind.Parry;
                    _resolved.Remove(c);
                    _activeParryCycle = c;
                    assignedCycle = c;
                    return true;
                }
            }
            return false;
        }

        public void BeginHold(int cycleIndex)
        {
            _holdingActive = true;
            _holdStartCycle = cycleIndex;
            if (!_notes.ContainsKey(cycleIndex + 2))
                _notes[cycleIndex + 2] = BeatNoteKind.HoldRelease;
            _holdReleaseCycle = cycleIndex + 2;
            _lastHoldEndCycle = _holdReleaseCycle;
        }

        public bool ReleaseHold(int cycleIndex, out int targetReleaseCycle)
        {
            targetReleaseCycle = _holdReleaseCycle;
            bool wasHolding = _holdingActive;
            _holdingActive = false;
            if (wasHolding && targetReleaseCycle >= 0)
            {
                _resolved.Add(targetReleaseCycle);
            }
            return wasHolding;
        }

        public void CancelHold()
        {
            _holdingActive = false;
        }

        public List<int> ScheduleLastStandBeats(int startCycle)
        {
            var list = new List<int>(3);
            for (int i = 0; i < 3; i++)
            {
                int c = startCycle + i;
                _notes[c] = BeatNoteKind.LastStandGold;
                _resolved.Remove(c);
                list.Add(c);
            }
            return list;
        }

        /// <summary>Returns cycles that have expired Forbidden notes so caller can award resist bonus.</summary>
        public int CollectExpiredForbidden(int passedCycleIndex)
        {
            _expiredScratch.Clear();
            foreach (var kv in _notes)
            {
                if (kv.Value == BeatNoteKind.Forbidden && kv.Key < passedCycleIndex && !_resolved.Contains(kv.Key))
                    _expiredScratch.Add(kv.Key);
            }
            int count = _expiredScratch.Count;
            for (int i = 0; i < count; i++)
                _resolved.Add(_expiredScratch[i]);
            return count;
        }
    }

    /// <summary>
    /// Tracks consecutive Great hits to trigger Fever (default 12 Greats).
    /// Good turns Fever OFF without breaking main ChainSystem; Miss turns Fever OFF.
    /// </summary>
    public class FeverTracker
    {
        public int Threshold { get; set; } = 12;
        public int ConsecutiveGreats { get; private set; }
        public bool IsActive { get; private set; }
        public int ActivationCount { get; private set; }
        public float MiniFeverRemaining { get; private set; }
        public float GoldBonusMult => IsActive ? 1.15f : 1.0f;
        public float DamageBonusMult => IsActive ? 1.15f : 1.0f;

        public void Reset()
        {
            ConsecutiveGreats = 0;
            IsActive = false;
            ActivationCount = 0;
            MiniFeverRemaining = 0f;
        }

        public void Tick(float dt)
        {
            if (MiniFeverRemaining > 0f)
            {
                MiniFeverRemaining = Math.Max(0f, MiniFeverRemaining - dt);
                if (MiniFeverRemaining <= 0f && ConsecutiveGreats < Threshold)
                    IsActive = false;
            }
        }

        public void TriggerMiniFever(float durationSeconds = 4.0f)
        {
            if (!IsActive) ActivationCount++;
            IsActive = true;
            MiniFeverRemaining = Math.Max(MiniFeverRemaining, durationSeconds);
        }

        /// <summary>Returns true if Fever just turned ON on this hit.</summary>
        public bool ApplyGrade(RhythmGrade grade)
        {
            if (grade == RhythmGrade.Great)
            {
                ConsecutiveGreats++;
                if (!IsActive && ConsecutiveGreats >= Threshold)
                {
                    IsActive = true;
                    ActivationCount++;
                    return true;
                }
                return false;
            }

            // Good or Miss ends Fever (ChainSystem keeps Good intact!)
            ConsecutiveGreats = 0;
            if (MiniFeverRemaining <= 0f)
                IsActive = false;
            return false;
        }
    }

    /// <summary>
    /// Weapon heat 0..1. Sweet spot 70-95% gives +35% fire damage.
    /// Hitting 100% triggers overheat jam + heat vent knockback blast (18s cooldown).
    /// </summary>
    public class WeaponHeatSystem
    {
        public float Heat01 { get; private set; }
        public float VentCooldownRemaining { get; private set; }
        public float VentCooldownDuration { get; set; } = 18f;
        public bool IsSweetSpot => Heat01 >= 0.70f && Heat01 <= 0.95f;
        public float DamageMultiplier => IsSweetSpot ? 1.35f : 1.0f;

        public void Reset()
        {
            Heat01 = 0f;
            VentCooldownRemaining = 0f;
        }

        public void Tick(float dt)
        {
            if (Heat01 > 0f)
                Heat01 = Math.Max(0f, Heat01 - dt * 0.06f);
            if (VentCooldownRemaining > 0f)
                VentCooldownRemaining = Math.Max(0f, VentCooldownRemaining - dt);
        }

        /// <summary>Returns true if hitting 100% triggered a Heat Vent Blast.</summary>
        public bool AddHeat(float delta)
        {
            Heat01 = Math.Max(0f, Math.Min(1f, Heat01 + delta));
            if (Heat01 >= 1f)
            {
                Heat01 = 0.30f;
                if (VentCooldownRemaining <= 0f)
                {
                    VentCooldownRemaining = VentCooldownDuration;
                    return true;
                }
            }
            return false;
        }

        public bool ApplyGrade(RhythmGrade grade)
        {
            return grade switch
            {
                RhythmGrade.Great => AddHeat(0.11f),
                RhythmGrade.Good => AddHeat(0.07f),
                RhythmGrade.Miss => AddHeat(0.28f),
                _ => false
            };
        }

        public void ReleaseHalfHeat()
        {
            Heat01 *= 0.5f;
        }
    }

    /// <summary>
    /// Decoupled Ultimate energy charged by Great/Good hits.
    /// Normal Ultimate uses Energy ONLY (does NOT consume Chain!).
    /// True Ultimate requires Energy full + >= 0.4s hold + >= chain.UltimateCost (sacrifices chain for 2.2x power).
    /// </summary>
    public class UltimateEnergySystem
    {
        public float Energy { get; private set; }
        public float MaxEnergy { get; set; } = 100f;
        public const float TrueUltimateHoldSeconds = 0.4f;
        public bool IsReady => Energy >= MaxEnergy - 0.001f;
        public float Fill01 => Math.Max(0f, Math.Min(1f, Energy / Math.Max(1f, MaxEnergy)));

        public void Reset() => Energy = 0f;
        public void SetEnergyForTest(float v) => Energy = Math.Max(0f, Math.Min(MaxEnergy, v));
        public void AddEnergy(float amount) => Energy = Math.Min(MaxEnergy, Math.Max(0f, Energy + amount));

        public void ApplyGrade(RhythmGrade grade, bool inFever)
        {
            if (grade == RhythmGrade.Great)
                Energy = Math.Min(MaxEnergy, Energy + (inFever ? 12f : 9f));
            else if (grade == RhythmGrade.Good)
                Energy = Math.Min(MaxEnergy, Energy + 3f);
        }

        public bool TryCastNormal()
        {
            if (!IsReady) return false;
            Energy = 0f;
            return true;
        }

        public bool TryCastTrue(ChainSystem chain, float holdSeconds)
        {
            if (!IsReady || chain == null || holdSeconds < TrueUltimateHoldSeconds) return false;
            if (!chain.TryConsumeUltimate()) return false;
            Energy = 0f;
            return true;
        }
    }

    /// <summary>
    /// Triggers once at 40% Wall HP and once at 15% Wall HP (max 2 per match, anti-farm latched).
    /// Grants 3 golden beats; hitting 3/3 Great heals +12% MaxHP and awards +30 Chain.
    /// </summary>
    public class LastStandController
    {
        public bool Used40 { get; private set; }
        public bool Used15 { get; private set; }
        public bool IsActive { get; private set; }
        public int TriggerCount => (Used40 ? 1 : 0) + (Used15 ? 1 : 0);
        public int GoldenHitsLanded { get; private set; }
        public int GoldenGreats { get; private set; }

        public void Reset()
        {
            Used40 = false;
            Used15 = false;
            IsActive = false;
            GoldenHitsLanded = 0;
            GoldenGreats = 0;
        }

        public bool CheckTrigger(float wallHp, float wallMaxHp)
        {
            if (IsActive || wallMaxHp <= 0f || wallHp <= 0f) return false;
            float ratio = wallHp / wallMaxHp;
            if (!Used40 && ratio <= 0.40f)
            {
                Used40 = true;
                IsActive = true;
                GoldenHitsLanded = 0;
                GoldenGreats = 0;
                return true;
            }
            if (!Used15 && ratio <= 0.15f)
            {
                Used15 = true;
                IsActive = true;
                GoldenHitsLanded = 0;
                GoldenGreats = 0;
                return true;
            }
            return false;
        }

        public LastStandOutcome RegisterGoldenBeat(RhythmGrade grade)
        {
            if (!IsActive) return LastStandOutcome.None;
            GoldenHitsLanded++;
            if (grade == RhythmGrade.Great) GoldenGreats++;
            else
            {
                IsActive = false;
                return LastStandOutcome.Failed;
            }

            if (GoldenHitsLanded >= 3)
            {
                IsActive = false;
                return GoldenGreats >= 3 ? LastStandOutcome.Success : LastStandOutcome.Failed;
            }
            return LastStandOutcome.None;
        }
    }
}
