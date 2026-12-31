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
    }

    /// <summary>
    /// Guarantees the between-wave upgrade screen ALWAYS presents strictly 3 large cards
    /// covering the 3 core pillars: Hero/Gun/Chain, Tower, and Wall/HP.
    /// </summary>
    public static class UpgradeOfferRules
    {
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

            // Pillar 0: Hero / Gun / Chain (guarantees clear Hero/Gun upgrade path!)
            list.Add(BuildHeroPillarOffer(cfg, purchases));

            // Pillar 1: Tower build / upgrade / card
            list.Add(BuildTowerPillarOffer(cfg, purchases, slot0Level, slot0Kind, slot1Level, slot1Kind));

            // Pillar 2: Wall HP / repair
            list.Add(BuildWallPillarOffer(cfg, purchases, wallHp, wallMaxHp, repairsThisWave));

            return list;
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
            {
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "NHÂN VẬT / SÚNG", heroCard, heroBought, "gun_main");
            }

            UpgradeCardDef chainCard = FindCard(cfg, UpgradeCardId.DurableChain);
            int chainBought = chainCard != null ? GetBought(purchases, UpgradeCardId.DurableChain) : int.MaxValue;
            if (chainCard != null && chainBought < chainCard.maxPurchasesPerMatch)
            {
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "NHÂN VẬT / CHUỖI", chainCard, chainBought, "fx_chain_flame");
            }

            UpgradeCardDef ultCard = FindCard(cfg, UpgradeCardId.UltimateDiscount);
            int ultBought = ultCard != null ? GetBought(purchases, UpgradeCardId.UltimateDiscount) : 0;
            if (ultCard != null)
            {
                return MakeCardOffer(BetweenWaveOfferKind.HeroCard, "TỐI ĐA / CHUỖI", ultCard, ultBought, "ui_btn_ultimate");
            }

            return new BetweenWaveOffer
            {
                Kind = BetweenWaveOfferKind.HeroCard,
                PillarLabel = "NHÂN VẬT / SÚNG",
                Title = "Sát thương +20%",
                LevelText = "Còn 0/2",
                EffectText = "Tăng sát thương bắn nhịp Hero +20%",
                Cost = 300,
                RemainingPurchases = 0,
                IconKey = "gun_main"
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
            if (slot1Level <= 0)
            {
                var def = cfg.GetTower(TowerKind.Cannon);
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = "Xây Tháp Pháo Nổ",
                    LevelText = "Lv.0 → Lv.1  (Còn 1)",
                    EffectText = $"ST {def.baseDamage:0} • Tốc {def.fireRate:0.0}/s\nNổ vùng {def.blastRadiusNorm * 100f:0}% ngang",
                    Cost = def.buildCost,
                    CurrentLevelOrBought = 0,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 1,
                    SlotIndex = 1,
                    TowerKind = TowerKind.Cannon,
                    IconKey = "tower_cannon"
                };
            }

            if (slot0Level < 3)
            {
                var kind = slot0Kind == TowerKind.None ? TowerKind.MachineGun : slot0Kind;
                var def = cfg.GetTower(kind);
                int nextLv = slot0Level + 1;
                int cost = slot0Level == 1 ? def.level2Cost : def.level3Cost;
                string eff = nextLv == 2
                    ? $"Tăng +{(def.level2DamageMult - 1f) * 100f:0}% ST\nBắn nhanh {def.fireRate:0.0}/s"
                    : "Xuyên mục tiêu\nTăng +25% tốc khi x20";
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = $"Nâng {def.displayName}",
                    LevelText = $"Lv.{slot0Level} → Lv.{nextLv}  (Còn {3 - slot0Level})",
                    EffectText = eff,
                    Cost = cost,
                    CurrentLevelOrBought = slot0Level,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 3 - slot0Level,
                    SlotIndex = 0,
                    TowerKind = kind,
                    IconKey = kind == TowerKind.MachineGun ? "tower_machine" : "tower_cannon"
                };
            }

            if (slot1Level < 3)
            {
                var kind = slot1Kind == TowerKind.None ? TowerKind.Cannon : slot1Kind;
                var def = cfg.GetTower(kind);
                int nextLv = slot1Level + 1;
                int cost = slot1Level == 1 ? def.level2Cost : def.level3Cost;
                string eff = nextLv == 2
                    ? $"Tăng +{(def.level2DamageMult - 1f) * 100f:0}% ST\nNổ vùng {def.blastRadiusNorm * 100f:0}% ngang"
                    : $"Nổ rộng +{(def.level3BlastMult - 1f) * 100f:0}%\nĐẩy lùi quái leo";
                return new BetweenWaveOffer
                {
                    Kind = BetweenWaveOfferKind.TowerBuildOrUpgrade,
                    PillarLabel = "THÁP PHÒNG THỦ",
                    Title = $"Nâng {def.displayName}",
                    LevelText = $"Lv.{slot1Level} → Lv.{nextLv}  (Còn {3 - slot1Level})",
                    EffectText = eff,
                    Cost = cost,
                    CurrentLevelOrBought = slot1Level,
                    MaxLevelOrBought = 3,
                    RemainingPurchases = 3 - slot1Level,
                    SlotIndex = 1,
                    TowerKind = kind,
                    IconKey = kind == TowerKind.MachineGun ? "tower_machine" : "tower_cannon"
                };
            }

            var towerCard = FindCard(cfg, UpgradeCardId.TowerDamage);
            int towerBought = towerCard != null ? GetBought(purchases, UpgradeCardId.TowerDamage) : 0;
            return MakeCardOffer(BetweenWaveOfferKind.TowerCard, "THÁP PHÒNG THỦ", towerCard, towerBought, "tower_machine");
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
                    IconKey = "fx_heal"
                };
            }

            var wallCard = FindCard(cfg, UpgradeCardId.WallMaxHp);
            int wallBought = wallCard != null ? GetBought(purchases, UpgradeCardId.WallMaxHp) : int.MaxValue;
            if (wallCard != null && wallBought < wallCard.maxPurchasesPerMatch)
            {
                return MakeCardOffer(BetweenWaveOfferKind.WallCard, "THÀNH / HP TỐI ĐA", wallCard, wallBought, "wall_full");
            }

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
                IconKey = "fx_heal"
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
                IconKey = iconKey
            };
        }
    }
}
