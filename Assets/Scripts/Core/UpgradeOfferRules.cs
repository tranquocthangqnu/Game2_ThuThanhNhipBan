using System;
using System.Collections.Generic;

namespace Game2.Core
{
    public enum BetweenWaveOfferKind
    {
        HeroCard,
        TowerBuildOrUpgrade,
        TowerCard,
        WallRepair,
        WallCard
    }

    public struct BetweenWaveOffer
    {
        public BetweenWaveOfferKind Kind;
        public string PillarLabel;
        public string Title;
        public string LevelText;
        public string EffectText;
        public int Cost;
        public int CurrentLevelOrBought;
        public int MaxLevelOrBought;
        public int RemainingPurchases;
        public int SlotIndex;
        public TowerKind TowerKind;
        public UpgradeCardDef CardDef;
        public string IconKey;
        public CardTag Tag;
        public bool IsRuleBreaker;
        public bool IsPact;
        public string DownsideText;
    }

    /// <summary>
    /// Guarantees the between-wave upgrade screen ALWAYS presents strictly 3 large cards
    /// covering the 3 core pillars: Hero/Gun/Chain, Tower, and Wall/HP.
    /// Legacy BuildThreeOffers is preserved for existing EditMode tests; BuildDotAOffers adds
    /// card tags, tag-evolution weighting, rule-breakers (max 2/match), pact downsides, and reroll costs.
    /// </summary>
    public static class UpgradeOfferRules
    {
        public const int MaxRuleBreakersPerMatch = 2;
        public const int TagEvolutionThreshold = 3;

        public static int GetRerollCost(int rerollsUsed)
        {
            return 50 + Math.Max(0, rerollsUsed) * 40;
        }

        public static string GetTagDisplayName(CardTag tag)
        {
            return tag switch
            {
                CardTag.Lightning => "SÉT",
                CardTag.Explosion => "NỔ",
                CardTag.Rhythm => "NHỊP",
                CardTag.Wall => "THÀNH",
                _ => ""
            };
        }

        public static string GetTowerIconKey(TowerKind kind)
        {
            return kind switch
            {
                TowerKind.MachineGun => "tower_machine",
                TowerKind.Cannon => "tower_cannon",
                TowerKind.Ice => "tower_ice",
                TowerKind.Lightning => "tower_lightning",
                _ => "tower_cannon"
            };
        }

        public static List<BetweenWaveOffer> BuildThreeOffers(
            GameConfigData cfg,
            Dictionary<UpgradeCardId, int> purchases,
            int slot0Level,
            TowerKind slot0Kind,
            int slot1Level,
            TowerKind slot1Kind,
            float wallHp,
            float wallMaxHp,
            int repairsThisWave)
        {
            var list = new List<BetweenWaveOffer>(3);
            list.Add(BuildHeroPillarOffer(cfg, purchases));
            list.Add(BuildTowerPillarOffer(cfg, purchases, slot0Level, slot0Kind, slot1Level, slot1Kind));
            list.Add(BuildWallPillarOffer(cfg, purchases, wallHp, wallMaxHp, repairsThisWave));
            return list;
        }

        public static List<BetweenWaveOffer> BuildDotAOffers(
            GameConfigData cfg,
            Dictionary<UpgradeCardId, int> purchases,
            Dictionary<CardTag, int> ownedTagCounts,
            int ruleBreakersBought,
            int slot0Level,
            TowerKind slot0Kind,
            int slot1Level,
            TowerKind slot1Kind,
            float wallHp,
            float wallMaxHp,
            int repairsThisWave,
            int rollSeed)
        {
            var rng = new Random(rollSeed);
            var list = new List<BetweenWaveOffer>(3);

            // Pillar 0: Weighted Hero / Rule-Breaker / Pact / Tag card
            var heroCard = PickWeightedCard(cfg, purchases, ownedTagCounts, ruleBreakersBought, rng, CardTag.Rhythm, CardTag.Lightning, CardTag.Explosion);
            if (heroCard != null)
            {
                int bought = GetBought(purchases, heroCard.id);
                string pillar = heroCard.isPact ? "GIAO KÈO" : (heroCard.isRuleBreaker ? "BẺ LUẬT" : "NHÂN VẬT / NHỊP");
                list.Add(MakeCardOffer(BetweenWaveOfferKind.HeroCard, pillar, heroCard, bought, IconForCard(heroCard)));
            }
            else
            {
                list.Add(BuildHeroPillarOffer(cfg, purchases));
            }

            // Pillar 1: Pre-selected Tower loadout build/upgrade (respects chosen 2-of-3 pair!)
            list.Add(BuildTowerPillarOffer(cfg, purchases, slot0Level, slot0Kind, slot1Level, slot1Kind));

            // Pillar 2: Wall Repair if low HP, else Wall/Fortress/IceNova card or Repair
            float hpRatio = wallMaxHp > 0f ? (wallHp / wallMaxHp) : 1f;
            int repairsLeft = Math.Max(0, cfg.maxRepairsPerWave - repairsThisWave);
            if (hpRatio < 0.65f && repairsLeft > 0)
            {
                list.Add(BuildWallPillarOffer(cfg, purchases, wallHp, wallMaxHp, repairsThisWave));
            }
            else
            {
                var wallCard = PickWeightedCard(cfg, purchases, ownedTagCounts, ruleBreakersBought, rng, CardTag.Wall, CardTag.Explosion, CardTag.None, excludeCardId: heroCard?.id);
                if (wallCard != null && wallCard.tag == CardTag.Wall)
                {
                    int bought = GetBought(purchases, wallCard.id);
                    list.Add(MakeCardOffer(BetweenWaveOfferKind.WallCard, "THÀNH / PHÒNG THỦ", wallCard, bought, IconForCard(wallCard)));
                }
                else
                {
                    list.Add(BuildWallPillarOffer(cfg, purchases, wallHp, wallMaxHp, repairsThisWave));
                }
            }

            return list;
        }

        private static string IconForCard(UpgradeCardDef c)
        {
            if (c == null) return "gun_main";
            if (c.isPact) return "fx_chain_flame";
            if (c.id == UpgradeCardId.UltimateDiscount) return "ui_btn_ultimate";
            if (c.id == UpgradeCardId.LightningStormCard || c.id == UpgradeCardId.ExtendedFever) return "fx_lightning";
            if (c.id == UpgradeCardId.IceNovaCard) return "fx_ice";
            if (c.id == UpgradeCardId.BlastWaveCard || c.id == UpgradeCardId.OverheatNova) return "fx_explosion";
            if (c.tag == CardTag.Wall) return "wall_full";
            return "gun_main";
        }

        private static UpgradeCardDef PickWeightedCard(
            GameConfigData cfg,
            Dictionary<UpgradeCardId, int> purchases,
            Dictionary<CardTag, int> ownedTagCounts,
            int ruleBreakersBought,
            Random rng,
            CardTag pref1,
            CardTag pref2,
            CardTag pref3,
            UpgradeCardId? excludeCardId = null)
        {
            if (cfg == null || cfg.upgradeCards == null || cfg.upgradeCards.Count == 0) return null;

            var candidates = new List<UpgradeCardDef>();
            var weights = new List<float>();
            float totalWeight = 0f;

            for (int i = 0; i < cfg.upgradeCards.Count; i++)
            {
                var c = cfg.upgradeCards[i];
                if (excludeCardId.HasValue && c.id == excludeCardId.Value) continue;
                int bought = GetBought(purchases, c.id);
                if (bought >= c.maxPurchasesPerMatch) continue;
                if (c.isRuleBreaker && ruleBreakersBought >= MaxRuleBreakersPerMatch) continue;

                float w = 1.0f;
                if (c.tag == pref1) w *= 1.8f;
                else if (c.tag == pref2) w *= 1.35f;
                else if (c.tag == pref3) w *= 1.15f;

                if (ownedTagCounts != null && c.tag != CardTag.None && ownedTagCounts.TryGetValue(c.tag, out int tc) && tc > 0)
                    w *= (1.0f + tc * 0.65f); // weighted boost for matching owned tags, never 100% guaranteed

                if (c.isRuleBreaker) w *= 0.85f;
                if (c.isPact) w *= 0.70f;

                candidates.Add(c);
                weights.Add(w);
                totalWeight += w;
            }

            if (candidates.Count == 0 || totalWeight <= 0f) return null;

            double r = rng.NextDouble() * totalWeight;
            float acc = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += weights[i];
                if (r <= acc) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        private static int GetBought(Dictionary<UpgradeCardId, int> purchases, UpgradeCardId id)
        {
            return (purchases != null && purchases.TryGetValue(id, out int c)) ? c : 0;
        }

        private static UpgradeCardDef FindCard(GameConfigData cfg, UpgradeCardId id)
        {
            if (cfg != null && cfg.upgradeCards != null)
            {
                for (int i = 0; i < cfg.upgradeCards.Count; i++)
                    if (cfg.upgradeCards[i].id == id) return cfg.upgradeCards[i];
            }
            return null;
        }

        private static BetweenWaveOffer BuildHeroPillarOffer(GameConfigData cfg, Dictionary<UpgradeCardId, int> purchases)
        {
            UpgradeCardDef heroCard = FindCard(cfg, UpgradeCardId.HeroDamage);
            int heroBought = heroCard != null ? GetBought(purchases, UpgradeCardId.HeroDamage) : int.MaxValue;
            if (heroCard != null && heroBought < heroCard.maxPurchasesPerMatch)
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "NHÂN VẬT / SÚNG", heroCard, heroBought, "gun_main");

            UpgradeCardDef chainCard = FindCard(cfg, UpgradeCardId.DurableChain);
            int chainBought = chainCard != null ? GetBought(purchases, UpgradeCardId.DurableChain) : int.MaxValue;
            if (chainCard != null && chainBought < chainCard.maxPurchasesPerMatch)
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "NHÂN VẬT / CHUỖI", chainCard, chainBought, "fx_chain_flame");

            UpgradeCardDef ultCard = FindCard(cfg, UpgradeCardId.UltimateDiscount);
            int ultBought = ultCard != null ? GetBought(purchases, UpgradeCardId.UltimateDiscount) : 0;
            if (ultCard != null)
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "TỐI ĐA / CHUỖI", ultCard, ultBought, "ui_btn_ultimate");

            return new BetweenWaveOffer
            {
                Kind = BetweenWaveOfferKind.HeroCard,
                PillarLabel = "NHÂN VẬT / SÚNG",
                Title = "Sát thương +25%",
                LevelText = "Còn 0/2",
                EffectText = "Tăng sát thương bắn nhịp Hero +25%",
                Cost = 300,
                RemainingPurchases = 0,
                IconKey = "gun_main"
            };
        }

        private static string GetTowerUpgradeEffectText(TowerKind kind, TowerStatDef def, int nextLv)
        {
            if (nextLv == 1)
            {
                return kind switch
                {
                    TowerKind.Ice => $"ST {def.baseDamage:0} • Chậm 45%\n3 đòn đóng băng",
                    TowerKind.Lightning => $"ST {def.baseDamage:0} • Nhảy {def.lightningBounces} quái\nGreat gọi sét phụ",
                    TowerKind.Cannon => $"ST {def.baseDamage:0} • Tốc {def.fireRate:0.0}/s\nNổ vùng {def.blastRadiusNorm * 100f:0}% ngang",
                    _ => $"ST {def.baseDamage:0} • Tốc {def.fireRate:0.0}/s"
                };
            }
            if (nextLv == 2)
                return $"Tăng +{(def.level2DamageMult - 1f) * 100f:0}% ST\nBắn nhanh {def.fireRate:0.0}/s";

            return kind switch
            {
                TowerKind.Ice => "Đóng băng lâu hơn\nVỡ băng lan rộng",
                TowerKind.Lightning => "Nhảy +1 mục tiêu\nTê liệt ngắt cắn",
                TowerKind.Cannon => $"Nổ rộng +{(def.level3BlastMult - 1f) * 100f:0}%\nĐẩy lùi quái leo",
                _ => "Xuyên mục tiêu\nTăng +25% tốc khi x20"
            };
        }

        private static BetweenWaveOffer BuildTowerPillarOffer(
            GameConfigData cfg,
            Dictionary<UpgradeCardId, int> purchases,
            int slot0Level,
            TowerKind slot0Kind,
            int slot1Level,
            TowerKind slot1Kind)
        {
            TowerKind targetSlot1Kind = slot1Kind == TowerKind.None ? TowerKind.Cannon : slot1Kind;
            if (slot1Level <= 0)
            {
                var def = cfg.GetTower(targetSlot1Kind);
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = $"Xây {def.displayName}",
                    LevelText = "Lv.0 → Lv.1  (Còn 1)",
                    EffectText = GetTowerUpgradeEffectText(targetSlot1Kind, def, 1),
                    Cost = def.buildCost,
                    CurrentLevelOrBought = 0,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 1,
                    SlotIndex = 1,
                    TowerKind = targetSlot1Kind,
                    IconKey = GetTowerIconKey(targetSlot1Kind),
                    Tag = targetSlot1Kind == TowerKind.Lightning ? CardTag.Lightning : (targetSlot1Kind == TowerKind.Ice ? CardTag.Wall : CardTag.Explosion)
                };
            }

            if (slot0Level < 3)
            {
                var kind = slot0Kind == TowerKind.None ? TowerKind.MachineGun : slot0Kind;
                var def = cfg.GetTower(kind);
                int nextLv = slot0Level + 1;
                int cost = slot0Level == 1 ? def.level2Cost : def.level3Cost;
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = $"Nâng {def.displayName}",
                    LevelText = $"Lv.{slot0Level} → Lv.{nextLv}  (Còn {3 - slot0Level})",
                    EffectText = GetTowerUpgradeEffectText(kind, def, nextLv),
                    Cost = cost,
                    CurrentLevelOrBought = slot0Level,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 3 - slot0Level,
                    SlotIndex = 0,
                    TowerKind = kind,
                    IconKey = GetTowerIconKey(kind),
                    Tag = kind == TowerKind.Lightning ? CardTag.Lightning : (kind == TowerKind.Ice ? CardTag.Wall : CardTag.Explosion)
                };
            }

            if (slot1Level < 3)
            {
                var kind = targetSlot1Kind;
                var def = cfg.GetTower(kind);
                int nextLv = slot1Level + 1;
                int cost = slot1Level == 1 ? def.level2Cost : def.level3Cost;
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = $"Nâng {def.displayName}",
                    LevelText = $"Lv.{slot1Level} → Lv.{nextLv}  (Còn {3 - slot1Level})",
                    EffectText = GetTowerUpgradeEffectText(kind, def, nextLv),
                    Cost = cost,
                    CurrentLevelOrBought = slot1Level,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 3 - slot1Level,
                    SlotIndex = 1,
                    TowerKind = kind,
                    IconKey = GetTowerIconKey(kind),
                    Tag = kind == TowerKind.Lightning ? CardTag.Lightning : (kind == TowerKind.Ice ? CardTag.Wall : CardTag.Explosion)
                };
            }

            var towerCard = FindCard(cfg, UpgradeCardId.TowerDamage);
            int towerBought = towerCard != null ? GetBought(purchases, UpgradeCardId.TowerDamage) : 0;
            return MakeCardOffer(BetweenWaveOfferKind.TowerCard, "THÁP PHÒNG THỦ", towerCard, towerBought, GetTowerIconKey(slot0Kind));
        }

        private static BetweenWaveOffer BuildWallPillarOffer(
            GameConfigData cfg,
            Dictionary<UpgradeCardId, int> purchases,
            float wallHp,
            float wallMaxHp,
            int repairsThisWave)
        {
            float hpRatio = wallMaxHp > 0f ? (wallHp / wallMaxHp) : 1f;
            int repairsLeft = Math.Max(0, cfg.maxRepairsPerWave - repairsThisWave);

            if (hpRatio < 0.65f && repairsLeft > 0)
            {
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.WallRepair,
                    PillarLabel = "THÀNH / HỒI HP",
                    Title = $"Sửa Thành +{cfg.repairAmount:0}",
                    LevelText = $"Còn {repairsLeft}/{cfg.maxRepairsPerWave} lượt đợt này",
                    EffectText = $"Hồi ngay +{cfg.repairAmount:0} HP thành\n({Math.Ceiling(wallHp):0}/{Math.Ceiling(wallMaxHp):0} HP)",
                    Cost = cfg.repairCost,
                    CurrentLevelOrBought = repairsThisWave,
                    MaxLevelOrBought = cfg.maxRepairsPerWave,
                    RemainingPurchases = repairsLeft,
                    IconKey = "fx_heal",
                    Tag = CardTag.Wall
                };
            }

            var wallCard = FindCard(cfg, UpgradeCardId.WallMaxHp);
            int wallBought = wallCard != null ? GetBought(purchases, UpgradeCardId.WallMaxHp) : int.MaxValue;
            if (wallCard != null && wallBought < wallCard.maxPurchasesPerMatch)
                return MakeCardOffer(BetweenWaveOfferKind.WallCard, "THÀNH / HP TỐI ĐA", wallCard, wallBought, "wall_full");

            return new BetweenWaveOffer
            {
                Kind = BetweenWaveOfferKind.WallRepair,
                PillarLabel = "THÀNH / HỒI HP",
                Title = $"Sửa Thành +{cfg.repairAmount:0}",
                LevelText = $"Còn {repairsLeft}/{cfg.maxRepairsPerWave} lượt đợt này",
                EffectText = $"Hồi ngay +{cfg.repairAmount:0} HP thành\n({Math.Ceiling(wallHp):0}/{Math.Ceiling(wallMaxHp):0} HP)",
                Cost = cfg.repairCost,
                CurrentLevelOrBought = repairsThisWave,
                MaxLevelOrBought = cfg.maxRepairsPerWave,
                RemainingPurchases = wallHp < wallMaxHp ? repairsLeft : 0,
                IconKey = "fx_heal",
                Tag = CardTag.Wall
            };
        }

        private static BetweenWaveOffer MakeCardOffer(
            BetweenWaveOfferKind kind,
            string pillar,
            UpgradeCardDef card,
            int bought,
            string iconKey)
        {
            int max = card != null ? card.maxPurchasesPerMatch : 2;
            int rem = Math.Max(0, max - bought);
            return new BetweenWaveOffer
            {
                Kind = kind,
                PillarLabel = pillar,
                Title = card != null ? card.title : "Nâng cấp",
                LevelText = $"Đã mua {bought}/{max}  (Còn {rem})",
                EffectText = card != null ? card.description : "",
                Cost = card != null ? card.cost : 300,
                CurrentLevelOrBought = bought,
                MaxLevelOrBought = max,
                RemainingPurchases = rem,
                CardDef = card,
                IconKey = iconKey,
                Tag = card != null ? card.tag : CardTag.None,
                IsRuleBreaker = card != null && card.isRuleBreaker,
                IsPact = card != null && card.isPact,
                DownsideText = card != null ? card.downsideText : ""
            };
        }
    }
}
