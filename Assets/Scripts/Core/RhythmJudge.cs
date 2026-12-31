using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public enum RhythmGrade
    {
        None,
        Miss,
        Good,
        Great
    }

    public enum TimingPreset
    {
        Default_90_210 = 0,
        Tight_75_180 = 1
    }

    public readonly struct RhythmEvalResult
    {
        public readonly RhythmGrade Grade;
        public readonly float DeltaMs;
        public readonly int CycleIndex;
        public readonly bool Accepted;

        public RhythmEvalResult(RhythmGrade grade, float deltaMs, int cycleIndex, bool accepted)
        {
            Grade = grade;
            DeltaMs = deltaMs;
            CycleIndex = cycleIndex;
            Accepted = accepted;
        }
    }

    public static class RhythmCalibrationMath
    {
        public const int MinOffsetMs = -200;
        public const int MaxOffsetMs = 200;
        public const int StepMs = 5;

        public static int ClampStep5(int ms)
        {
            int clamped = Math.Max(MinOffsetMs, Math.Min(MaxOffsetMs, ms));
            return (int)Math.Round(clamped / (double)StepMs) * StepMs;
        }

        public static int ComputeMedianOffsetMs(IList<float> sampleDeltasMs)
        {
            if (sampleDeltasMs == null || sampleDeltasMs.Count == 0)
                return 0;

            var sorted = new List<float>(sampleDeltasMs.Count);
            for (int i = 0; i < sampleDeltasMs.Count; i++)
                sorted.Add(sampleDeltasMs[i]);
            sorted.Sort();

            int mid = sorted.Count / 2;
            float median = (sorted.Count % 2 == 1)
                ? sorted[mid]
                : (sorted[mid - 1] + sorted[mid]) * 0.5f;

            return ClampStep5((int)Math.Round(median));
        }
    }

    /// <summary>
    /// Drift-free rhythm clock backed by AudioSettings.dspTime (or any monotonic double source).
    /// Accumulates pause intervals instead of summing Time.deltaTime.
    /// </summary>
    public class RhythmDspClock
    {
        private double _originDsp;
        private double _pausedAccum;
        private double _pauseStartDsp;
        private bool _isPaused;
        private double _lastBattleTime;

        public double BattleTime => _lastBattleTime;
        public bool IsPaused => _isPaused;

        public void Reset(double currentDspTime)
        {
            _originDsp = currentDspTime;
            _pausedAccum = 0.0;
            _pauseStartDsp = 0.0;
            _isPaused = false;
            _lastBattleTime = 0.0;
        }

        public void SetPaused(bool paused, double currentDspTime)
        {
            if (paused == _isPaused) return;
            if (paused)
            {
                _isPaused = true;
                _pauseStartDsp = currentDspTime;
            }
            else
            {
                _pausedAccum += Math.Max(0.0, currentDspTime - _pauseStartDsp);
                _isPaused = false;
            }
        }

        public double Sample(double currentDspTime)
        {
            if (_isPaused) return _lastBattleTime;
            double t = currentDspTime - _originDsp - _pausedAccum;
            if (t < _lastBattleTime) return _lastBattleTime;
            _lastBattleTime = t;
            return _lastBattleTime;
        }
    }

    /// <summary>
    /// FPS-independent rhythm timing judge using AudioSettings.dspTime seconds.
    /// Default: Great <= 90ms, Good 91-210ms, Miss > 210ms.
    /// Optional tight debug preset: Great <= 75ms, Good 76-180ms, Miss > 180ms.
    /// One judged shot per cycle (anti-spam) with 45ms input buffer and 0.4s overheat on Miss.
    /// </summary>
    public class RhythmJudge
    {
        public float CycleSeconds { get; private set; }
        public float GreatWindowMs { get; private set; }
        public float GoodWindowMs { get; private set; }
        public float InputBufferMs { get; private set; }
        public float OverheatSeconds { get; private set; }
        public TimingPreset ActiveTimingPreset { get; private set; } = TimingPreset.Default_90_210;

        public int AudioOffsetMs { get; set; }
        public int InputOffsetMs { get; set; }
        public int TotalOffsetMs => AudioOffsetMs + InputOffsetMs;

        /// <summary>Legacy alias mapping to InputOffsetMs for backward compatibility.</summary>
        public int OffsetMs
        {
            get => InputOffsetMs;
            set => InputOffsetMs = value;
        }

        private double _startTime;
        private int _lastJudgedCycle = -1;
        private double _overheatUntil = -1.0;

        public RhythmJudge(
            float cycleSeconds = 0.65f,
            float greatWindowMs = 90f,
            float goodWindowMs = 210f,
            float inputBufferMs = 45f,
            float overheatSeconds = 0.4f,
            int offsetMs = 0)
        {
            CycleSeconds = cycleSeconds;
            GreatWindowMs = greatWindowMs;
            GoodWindowMs = goodWindowMs;
            InputBufferMs = inputBufferMs;
            OverheatSeconds = overheatSeconds;
            InputOffsetMs = offsetMs;
            AudioOffsetMs = 0;
            _startTime = 0.0;
        }

        public void SetTimingPreset(TimingPreset preset)
        {
            ActiveTimingPreset = preset;
            if (preset == TimingPreset.Tight_75_180)
            {
                GreatWindowMs = 75f;
                GoodWindowMs = 180f;
            }
            else
            {
                GreatWindowMs = 90f;
                GoodWindowMs = 210f;
            }
        }

        public void SetTimingWindows(float greatMs, float goodMs)
        {
            GreatWindowMs = Math.Max(20f, greatMs);
            GoodWindowMs = Math.Max(GreatWindowMs + 10f, goodMs);
        }

        public void SetCycleSeconds(float cycleSeconds)
        {
            CycleSeconds = Math.Max(0.35f, cycleSeconds);
        }

        public void Reset(double nowRealtime)
        {
            _startTime = nowRealtime;
            _lastJudgedCycle = -1;
            _overheatUntil = -1.0;
        }

        public bool IsOverheated(double nowRealtime)
        {
            return nowRealtime < _overheatUntil;
        }

        public float GetOverheatRemaining(double nowRealtime)
        {
            return nowRealtime < _overheatUntil ? (float)(_overheatUntil - nowRealtime) : 0f;
        }

        public float GetOverheatProgress01(double nowRealtime)
        {
            return Math.Max(0f, Math.Min(1f, GetOverheatRemaining(nowRealtime) / Math.Max(0.01f, OverheatSeconds)));
        }

        public void TriggerOverheat(double nowRealtime)
        {
            _overheatUntil = nowRealtime + OverheatSeconds;
        }

        /// <summary>
        /// Normalized ring shrink progress (0..1 around the beat).
        /// Beat hits at exact integer multiples of CycleSeconds.
        /// </summary>
        public float GetBeatProgress01(double nowRealtime)
        {
            double shifted = (nowRealtime - _startTime) - (TotalOffsetMs * 0.001);
            if (shifted < 0.0) shifted = 0.0;
            double mod = shifted % CycleSeconds;
            return (float)(mod / CycleSeconds);
        }

        public int GetCurrentCycleIndex(double nowRealtime)
        {
            double shifted = (nowRealtime - _startTime) - (TotalOffsetMs * 0.001);
            return (int)Math.Round(shifted / CycleSeconds);
        }

        public int GetPassedCycleIndex(double nowRealtime)
        {
            double shifted = (nowRealtime - _startTime) - (TotalOffsetMs * 0.001);
            return (int)Math.Floor(shifted / CycleSeconds);
        }

        public float GetDeltaMsToNearestBeat(double nowRealtime, out int nearestCycle)
        {
            double shifted = (nowRealtime - _startTime) - (TotalOffsetMs * 0.001);
            nearestCycle = (int)Math.Round(shifted / CycleSeconds);
            double beatTime = nearestCycle * CycleSeconds;
            return (float)(Math.Abs(shifted - beatTime) * 1000.0);
        }

        public float GetSignedDeltaMsToNearestBeat(double nowRealtime, out int nearestCycle)
        {
            double shifted = (nowRealtime - _startTime) - (TotalOffsetMs * 0.001);
            nearestCycle = (int)Math.Round(shifted / CycleSeconds);
            double beatTime = nearestCycle * CycleSeconds;
            return (float)((shifted - beatTime) * 1000.0);
        }

        public static RhythmGrade GradeFromDeltaMs(float absDeltaMs, float greatMs = 90f, float goodMs = 210f)
        {
            if (absDeltaMs <= greatMs) return RhythmGrade.Great;
            if (absDeltaMs <= goodMs) return RhythmGrade.Good;
            return RhythmGrade.Miss;
        }

        public RhythmEvalResult JudgeTap(double nowRealtime, bool hideGoodAsMiss = false)
        {
            if (IsOverheated(nowRealtime))
                return new RhythmEvalResult(RhythmGrade.None, 0f, _lastJudgedCycle, false);

            float deltaMs = GetDeltaMsToNearestBeat(nowRealtime, out int nearestCycle);

            // Anti-spam: strictly one scored shot per rhythm cycle
            if (nearestCycle == _lastJudgedCycle)
                return new RhythmEvalResult(RhythmGrade.None, deltaMs, nearestCycle, false);

            RhythmGrade grade = GradeFromDeltaMs(deltaMs, GreatWindowMs, GoodWindowMs);

            if (grade == RhythmGrade.Miss && deltaMs <= GoodWindowMs + InputBufferMs && (nowRealtime - _startTime) >= 0.0)
            {
                if (deltaMs <= GoodWindowMs)
                    grade = RhythmGrade.Good;
            }

            if (hideGoodAsMiss && grade == RhythmGrade.Good)
                grade = RhythmGrade.Miss;

            _lastJudgedCycle = nearestCycle;
            if (grade == RhythmGrade.Miss)
            {
                _overheatUntil = nowRealtime + OverheatSeconds;
            }

            return new RhythmEvalResult(grade, deltaMs, nearestCycle, true);
        }
    }
}
