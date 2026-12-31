using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public readonly struct AutoplayLaunchConfig
    {
        public readonly bool Enabled;
        public readonly string Profile;
        public readonly int Seed;
        public readonly TimingPreset TimingPreset;

        public AutoplayLaunchConfig(bool enabled, string profile, int seed, TimingPreset timingPreset = TimingPreset.Default_90_210)
        {
            Enabled = enabled;
            Profile = string.IsNullOrWhiteSpace(profile) ? "realistic" : profile.Trim().ToLowerInvariant();
            Seed = seed;
            TimingPreset = timingPreset;
        }

        public static AutoplayLaunchConfig Disabled => new AutoplayLaunchConfig(false, "realistic", AutoplayPolicy.DefaultSeed);

        public static AutoplayLaunchConfig ParseFromFlags(bool enabledFlag, string profileFlag, int seedFlag, TimingPreset timingPreset = TimingPreset.Default_90_210)
        {
            if (!enabledFlag) return Disabled;
            int seed = seedFlag != 0 ? seedFlag : AutoplayPolicy.DefaultSeed;
            return new AutoplayLaunchConfig(true, profileFlag, seed, timingPreset);
        }
    }

    /// <summary>
    /// Deterministic, rule-compliant autoplay decision policy supporting casual / realistic / perfect profiles.
    /// Does not modify combat stats, economy, or enemy HP.
    /// </summary>
    public class AutoplayPolicy
    {
        public const int DefaultSeed = 20260417;

        public readonly string Profile;
        public readonly int Seed;
        private readonly Random _rng;
        private readonly Random _offsetRng;
        private readonly Random _mechRng;

        public AutoplayPolicy(int seed = DefaultSeed, string profile = "realistic")
        {
            Seed = seed;
            Profile = string.IsNullOrWhiteSpace(profile) ? "realistic" : profile.Trim().ToLowerInvariant();
            _rng = new Random(seed);
            _offsetRng = new Random(seed ^ 0x5A5A5A);
            _mechRng = new Random(seed ^ 0x2C2C2C);
        }

        public RhythmGrade SampleNextGrade(bool highPriorityTarget)
        {
            double roll = _rng.NextDouble();

            if (Profile == "casual")
            {
                if (highPriorityTarget)
                {
                    if (roll < 0.72) return RhythmGrade.Great;
                    if (roll < 0.94) return RhythmGrade.Good;
                    return RhythmGrade.Miss;
                }
                if (roll < 0.66) return RhythmGrade.Great;
                if (roll < 0.91) return RhythmGrade.Good;
                return RhythmGrade.Miss;
            }

            if (Profile == "perfect")
            {
                if (highPriorityTarget)
                {
                    if (roll < 0.996) return RhythmGrade.Great;
                    return RhythmGrade.Good;
                }
                if (roll < 0.982) return RhythmGrade.Great;
                if (roll < 0.999) return RhythmGrade.Good;
                return RhythmGrade.Miss;
            }

            // Default realistic profile: centered at 84% Great, 13% Good, 3% Miss (matches legacy test!)
            if (highPriorityTarget)
            {
                if (roll < 0.92) return RhythmGrade.Great;
                if (roll < 0.99) return RhythmGrade.Good;
                return RhythmGrade.Miss;
            }

            if (roll < 0.84) return RhythmGrade.Great;
            if (roll < 0.97) return RhythmGrade.Good;
            return RhythmGrade.Miss;
        }

        public bool ShouldResistForbidden()
        {
            double r = _mechRng.NextDouble();
            return Profile switch
            {
                "casual" => r < 0.78,
                "perfect" => r < 0.99,
                _ => r < 0.92
            };
        }

        public bool ShouldSucceedHoldRelease()
        {
            double r = _mechRng.NextDouble();
            return Profile switch
            {
                "casual" => r < 0.68,
                "perfect" => r < 0.98,
                _ => r < 0.88
            };
        }

        public bool ShouldUseTrueUltimate(bool energyReady, bool canSacrificeChain, bool bossActive, int engageCount)
        {
            return ShouldUseTrueUltimate(energyReady, canSacrificeChain, bossActive, engageCount, 50);
        }

        public bool ShouldUseTrueUltimate(bool energyReady, bool canSacrificeChain, bool bossActive, int engageCount, int currentChain)
        {
            if (!energyReady || !canSacrificeChain) return false;
            if (Profile == "casual") return false;
            if (Profile == "perfect") return bossActive && currentChain >= 115;
            return bossActive ? currentChain >= 90 : (currentChain >= 115 && engageCount >= 10);
        }

        public double GetTapOffsetSeconds(RhythmGrade desiredGrade)
        {
            return GetTapOffsetSeconds(desiredGrade, TimingPreset.Default_90_210);
        }

        public double GetTapOffsetSeconds(RhythmGrade desiredGrade, TimingPreset preset)
        {
            if (preset == TimingPreset.Tight_75_180)
            {
                return desiredGrade switch
                {
                    RhythmGrade.Great => 0.012 + _offsetRng.NextDouble() * 0.025,  // 12–37 ms (<= 75 ms)
                    RhythmGrade.Good => 0.105 + _offsetRng.NextDouble() * 0.030,   // 105–135 ms (76–180 ms)
                    _ => 0.220 + _offsetRng.NextDouble() * 0.025                   // 220–245 ms (> 180 ms)
                };
            }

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

        public static bool ShouldReroll(IList<BetweenWaveOffer> offers, int currentGold, int rerollsUsed, int waveIndex)
        {
            if (rerollsUsed >= 2 || waveIndex < 2) return false;
            int cost = UpgradeOfferRules.GetRerollCost(rerollsUsed);
            if (currentGold < cost + 220) return false;
            for (int i = 0; i < offers.Count; i++)
            {
                if (offers[i].RemainingPurchases > 0 && offers[i].Cost <= currentGold && offers[i].Kind == BetweenWaveOfferKind.TowerBuildOrUpgrade)
                    return false;
            }
            return true;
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
                    if (o.CardDef.isPact) return wallHpRatio > 0.70f ? 74 : 25;
                    if (o.CardDef.isRuleBreaker)
                        return o.CardDef.id == UpgradeCardId.AllOrNothing ? 20 : 78;
                    return o.CardDef.id switch
                    {
                        UpgradeCardId.HeroDamage => 80,
                        UpgradeCardId.UltimateDiscount => 70,
                        UpgradeCardId.DurableChain => 65,
                        _ => 68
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
