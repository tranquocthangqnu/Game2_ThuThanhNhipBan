using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public readonly struct AutoplayLaunchConfig
    {
        public readonly bool Enabled;
        public readonly string Profile;
        public readonly int Seed;

        public AutoplayLaunchConfig(bool enabled, string profile, int seed)
        {
            Enabled = enabled;
            Profile = string.IsNullOrWhiteSpace(profile) ? "realistic" : profile.Trim().ToLowerInvariant();
            Seed = seed;
        }

        public static AutoplayLaunchConfig Disabled => new AutoplayLaunchConfig(false, "realistic", AutoplayPolicy.DefaultSeed);

        public static AutoplayLaunchConfig ParseFromFlags(bool enabledFlag, string profileFlag, int seedFlag)
        {
            if (!enabledFlag) return Disabled;
            int seed = seedFlag != 0 ? seedFlag : AutoplayPolicy.DefaultSeed;
            return new AutoplayLaunchConfig(true, profileFlag, seed);
        }
    }

    /// <summary>
    /// Deterministic, rule-compliant autoplay decision policy for automated device testing.
    /// Does not modify combat stats, economy, or enemy HP.
    /// </summary>
    public class AutoplayPolicy
    {
        public const int DefaultSeed = 20260417;

        public readonly string Profile;
        public readonly int Seed;
        private readonly Random _rng;
        private readonly Random _offsetRng;

        public AutoplayPolicy(int seed = DefaultSeed, string profile = "realistic")
        {
            Seed = seed;
            Profile = string.IsNullOrWhiteSpace(profile) ? "realistic" : profile.Trim().ToLowerInvariant();
            _rng = new Random(seed);
            _offsetRng = new Random(seed ^ 0x5A5A5A);
        }

        public RhythmGrade SampleNextGrade(bool highPriorityTarget)
        {
            double roll = _rng.NextDouble();
            if (highPriorityTarget)
            {
                // On shield/boss weakpoint targets, bot focuses harder to break shields/stun boss.
                if (roll < 0.92) return RhythmGrade.Great;
                if (roll < 0.99) return RhythmGrade.Good;
                return RhythmGrade.Miss;
            }

            // Default realistic profile: centered at 84% Great, 13% Good, 3% Miss (target 80-88 / 10-17 / 2-4)
            if (roll < 0.84) return RhythmGrade.Great;
            if (roll < 0.97) return RhythmGrade.Good;
            return RhythmGrade.Miss;
        }

        /// <summary>
        /// Offset in seconds after beat center, chosen comfortably inside each timing window
        /// so minor Android frame jitter does not flip the intended grade.
        /// </summary>
        public double GetTapOffsetSeconds(RhythmGrade desiredGrade)
        {
            return desiredGrade switch
            {
                RhythmGrade.Great => 0.015 + _offsetRng.NextDouble() * 0.025,  // 15–40 ms (<= 90 ms)
                RhythmGrade.Good => 0.125 + _offsetRng.NextDouble() * 0.030,   // 125–155 ms (91–210 ms)
                _ => 0.250 + _offsetRng.NextDouble() * 0.025                   // 250–275 ms (> 210 ms)
            };
        }

        public static int SelectBestUpgradeIndex(IList<BetweenWaveOffer> offers, int currentGold, float wallHpRatio)
        {
            if (offers == null || offers.Count == 0) return -1;

            int bestIdx = -1;
            int bestScore = int.MinValue;
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                if (o.RemainingPurchases <= 0 || o.Cost > currentGold) continue;

                int score = ScoreOffer(o, wallHpRatio);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private static int ScoreOffer(BetweenWaveOffer o, float wallHpRatio)
        {
            switch (o.Kind)
            {
                case BetweenWaveOfferKind.WallRepair:
                    return wallHpRatio < 0.50f ? 100 : 40;
                case BetweenWaveOfferKind.TowerBuildOrUpgrade:
                    return o.CurrentLevelOrBought == 0 ? 95 : 85;
                case BetweenWaveOfferKind.HeroCard:
                    if (o.CardDef == null) return 60;
                    return o.CardDef.id switch
                    {
                        UpgradeCardId.HeroDamage => 80,
                        UpgradeCardId.UltimateDiscount => 70,
                        UpgradeCardId.DurableChain => 65,
                        _ => 60
                    };
                case BetweenWaveOfferKind.TowerCard:
                    return 75;
                case BetweenWaveOfferKind.WallCard:
                    return 55;
                default:
                    return 0;
            }
        }

        public static bool ShouldCastUltimate(bool canUseUltimate, int engageZoneEnemyCount, bool bossActive, float wallHpRatio)
        {
            if (!canUseUltimate || engageZoneEnemyCount <= 0) return false;
            return bossActive || engageZoneEnemyCount >= 6 || (wallHpRatio <= 0.45f && engageZoneEnemyCount >= 3);
        }
    }
}
