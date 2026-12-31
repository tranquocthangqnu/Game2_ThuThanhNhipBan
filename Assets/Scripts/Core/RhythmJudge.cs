using System;

namespace Game2.Core
{
    public enum RhythmGrade
    {
        None,
        Miss,
        Good,
        Great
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

    /// <summary>
    /// FPS-independent rhythm timing judge using realtime seconds.
    /// Great <= 90ms, Good 91-210ms, Miss > 210ms.
    /// One judged shot per cycle (anti-spam) with 45ms input buffer and 0.4s overheat on Miss.
    /// </summary>
    public class RhythmJudge
    {
        public float CycleSeconds { get; private set; }
        public float GreatWindowMs { get; private set; }
        public float GoodWindowMs { get; private set; }
        public float InputBufferMs { get; private set; }
        public float OverheatSeconds { get; private set; }
        public int OffsetMs { get; set; }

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
            OffsetMs = offsetMs;
            _startTime = 0.0;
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
        /// Normalized ring shrink progress (1 -> 0 -> 1 around the beat).
        /// Beat hits at exact integer multiples of CycleSeconds.
        /// </summary>
        public float GetBeatProgress01(double nowRealtime)
        {
            double shifted = (nowRealtime - _startTime) - (OffsetMs * 0.001);
            if (shifted < 0.0) shifted = 0.0;
            double mod = shifted % CycleSeconds;
            return (float)(mod / CycleSeconds);
        }

        public int GetCurrentCycleIndex(double nowRealtime)
        {
            double shifted = (nowRealtime - _startTime) - (OffsetMs * 0.001);
            return (int)Math.Round(shifted / CycleSeconds);
        }

        public float GetDeltaMsToNearestBeat(double nowRealtime, out int nearestCycle)
        {
            double shifted = (nowRealtime - _startTime) - (OffsetMs * 0.001);
            nearestCycle = (int)Math.Round(shifted / CycleSeconds);
            double beatTime = nearestCycle * CycleSeconds;
            return (float)(Math.Abs(shifted - beatTime) * 1000.0);
        }

        public static RhythmGrade GradeFromDeltaMs(float absDeltaMs, float greatMs = 90f, float goodMs = 210f)
        {
            if (absDeltaMs <= greatMs) return RhythmGrade.Great;
            if (absDeltaMs <= goodMs) return RhythmGrade.Good;
            return RhythmGrade.Miss;
        }

        public RhythmEvalResult JudgeTap(double nowRealtime)
        {
            if (IsOverheated(nowRealtime))
                return new RhythmEvalResult(RhythmGrade.None, 0f, _lastJudgedCycle, false);

            float deltaMs = GetDeltaMsToNearestBeat(nowRealtime, out int nearestCycle);

            // Anti-spam: strictly one scored shot per rhythm cycle
            if (nearestCycle == _lastJudgedCycle)
                return new RhythmEvalResult(RhythmGrade.None, deltaMs, nearestCycle, false);

            RhythmGrade grade = GradeFromDeltaMs(deltaMs, GreatWindowMs, GoodWindowMs);

            // Small forgiveness if player taps slightly inside input buffer past Great/Good boundary
            if (grade == RhythmGrade.Miss && deltaMs <= GoodWindowMs + InputBufferMs && (nowRealtime - _startTime) >= 0.0)
            {
                // Still Miss if clearly beyond GoodWindowMs, unless exact cycle start edge
                if (deltaMs <= GoodWindowMs)
                    grade = RhythmGrade.Good;
            }

            _lastJudgedCycle = nearestCycle;
            if (grade == RhythmGrade.Miss)
            {
                _overheatUntil = nowRealtime + OverheatSeconds;
            }

            return new RhythmEvalResult(grade, deltaMs, nearestCycle, true);
        }
    }
}
