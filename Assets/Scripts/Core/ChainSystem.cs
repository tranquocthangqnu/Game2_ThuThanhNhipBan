using System;

namespace Game2.Core
{
    public enum MilestoneTier
    {
        None = 0,
        Ricochet10 = 1,
        Pierce25 = 2,
        ChainLightning50 = 3,
        BulletRain100 = 4
    }

    /// <summary>
    /// Tracks rhythm chain, timed milestones (10/25/50/100), consecutive miss tier demotion,
    /// and Ultimate chain cost (50, or 40 with upgrade).
    /// Milestone 10 does NOT speed up the rhythm ring.
    /// </summary>
    public class ChainSystem
    {
        public int CurrentChain { get; private set; }
        public int BestChain { get; private set; }
        public int GreatCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }
        public const int MaxAuxiliaryChainPerMatch = 10;
        public int AuxiliaryChainEarned { get; private set; }
        public int ConsecutiveMisses { get; private set; }
        public int MissPenalty { get; set; } = 3;
        public int UltimateCost { get; set; } = 50;

        public MilestoneTier ActiveTier { get; private set; } = MilestoneTier.None;
        public float TierRemainingSeconds { get; private set; }

        public bool CanUseUltimate => CurrentChain >= UltimateCost;
        public int ChainNeededForUltimate => Math.Max(0, UltimateCost - CurrentChain);

        public void Reset()
        {
            CurrentChain = 0;
            BestChain = 0;
            AuxiliaryChainEarned = 0;
            GreatCount = 0;
            GoodCount = 0;
            MissCount = 0;
            ConsecutiveMisses = 0;
            ActiveTier = MilestoneTier.None;
            TierRemainingSeconds = 0f;
        }

        /// <summary>
        /// Grants auxiliary chain (Forbidden resist, Hold-Release, Last Stand) strictly capped per match
        /// so secondary sources cannot inflate the displayed/accumulated rhythm chain.
        /// </summary>
        public int ApplyAuxiliaryChainBonus(int requestedAmount)
        {
            if (requestedAmount <= 0) return 0;
            int remaining = Math.Max(0, MaxAuxiliaryChainPerMatch - AuxiliaryChainEarned);
            int applied = Math.Min(requestedAmount, remaining);
            if (applied <= 0) return 0;
            AuxiliaryChainEarned += applied;
            CurrentChain += applied;
            if (CurrentChain > BestChain) BestChain = CurrentChain;
            RefreshMilestoneFromChain(activateIfHigher: true);
            return applied;
        }

        public void SetChainForTest(int value)
        {
            CurrentChain = Math.Max(0, value);
            if (CurrentChain > BestChain) BestChain = CurrentChain;
            RefreshMilestoneFromChain(activateIfHigher: true);
        }

        public void Tick(float deltaTime)
        {
            if (ActiveTier != MilestoneTier.None && TierRemainingSeconds > 0f)
            {
                TierRemainingSeconds -= deltaTime;
                if (TierRemainingSeconds <= 0f)
                {
                    TierRemainingSeconds = 0f;
                    ActiveTier = MilestoneTier.None;
                }
            }
        }

        public MilestoneTier ApplyGrade(RhythmGrade grade)
        {
            switch (grade)
            {
                case RhythmGrade.Great:
                    GreatCount++;
                    ConsecutiveMisses = 0;
                    CurrentChain += (CurrentChain < 20 ? 2 : 1);
                    if (CurrentChain > BestChain) BestChain = CurrentChain;
                    RefreshMilestoneFromChain(activateIfHigher: true);
                    break;

                case RhythmGrade.Good:
                    GoodCount++;
                    ConsecutiveMisses = 0;
                    if (CurrentChain < 40) CurrentChain += 1;
                    if (CurrentChain > BestChain) BestChain = CurrentChain;
                    RefreshMilestoneFromChain(activateIfHigher: true);
                    break;

                case RhythmGrade.Miss:
                    MissCount++;
                    ConsecutiveMisses++;
                    CurrentChain = Math.Max(0, CurrentChain - MissPenalty);
                    if (ConsecutiveMisses >= 3)
                    {
                        DemoteTierByOne();
                        ConsecutiveMisses = 0;
                    }
                    break;
            }
            return ActiveTier;
        }

        public bool TryConsumeUltimate()
        {
            if (!CanUseUltimate) return false;
            CurrentChain -= UltimateCost;
            return true;
        }

        public int GetNextMilestoneTarget()
        {
            if (CurrentChain < 10) return 10;
            if (CurrentChain < 25) return 25;
            if (CurrentChain < 50) return 50;
            if (CurrentChain < 100) return 100;
            return 100;
        }

        public float GetMilestoneProgress01()
        {
            if (CurrentChain < 10) return CurrentChain / 10f;
            if (CurrentChain < 25) return (CurrentChain - 10) / 15f;
            if (CurrentChain < 50) return (CurrentChain - 25) / 25f;
            if (CurrentChain < 100) return (CurrentChain - 50) / 50f;
            return 1f;
        }

        public static float GetTierDuration(MilestoneTier tier)
        {
            switch (tier)
            {
                case MilestoneTier.Ricochet10: return 5f;
                case MilestoneTier.Pierce25: return 6f;
                case MilestoneTier.ChainLightning50: return 6f;
                case MilestoneTier.BulletRain100: return 4f;
                default: return 0f;
            }
        }

        public static string GetTierLabel(MilestoneTier tier)
        {
            switch (tier)
            {
                case MilestoneTier.Ricochet10: return "NẢY x1";
                case MilestoneTier.Pierce25: return "XUYÊN x2";
                case MilestoneTier.ChainLightning50: return "SÉT x3";
                case MilestoneTier.BulletRain100: return "MƯA ĐẠN";
                default: return "";
            }
        }

        private void RefreshMilestoneFromChain(bool activateIfHigher)
        {
            MilestoneTier reached = MilestoneTier.None;
            if (CurrentChain >= 100) reached = MilestoneTier.BulletRain100;
            else if (CurrentChain >= 50) reached = MilestoneTier.ChainLightning50;
            else if (CurrentChain >= 25) reached = MilestoneTier.Pierce25;
            else if (CurrentChain >= 10) reached = MilestoneTier.Ricochet10;

            if (reached != MilestoneTier.None && (activateIfHigher && reached >= ActiveTier))
            {
                ActiveTier = reached;
                TierRemainingSeconds = GetTierDuration(reached);
            }
        }

        private void DemoteTierByOne()
        {
            if (ActiveTier == MilestoneTier.None) return;
            ActiveTier = (MilestoneTier)((int)ActiveTier - 1);
            TierRemainingSeconds = ActiveTier == MilestoneTier.None ? 0f : GetTierDuration(ActiveTier);
        }
    }
}
