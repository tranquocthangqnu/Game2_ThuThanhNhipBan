using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game2.Core
{
    public enum EnemyKind
    {
        Normal,
        Fast,
        Armor,
        Shield,
        Explosive,
        Boss
    }

    public enum TowerKind
    {
        None,
        MachineGun,
        Cannon
    }

    public enum UpgradeCardId
    {
        HeroDamage,
        TowerDamage,
        WallMaxHp,
        DurableChain,
        UltimateDiscount
    }

    [Serializable]
    public class EnemyStatDef
    {
        public EnemyKind kind;
        public string displayName;
        public float maxHp;
        public float moveSpeed;
        public float wallDamage;
        public float attackInterval;
        public int goldReward;
        public float towerDamageMultiplier = 1f;
        public bool requiresGreatForShield;
        public bool explodesOnGreatKill;
        public float explosionDamage;
        public float explosionRadiusNorm;
        public float weakpointGreatMultiplier = 1f;
        public int weakpointHitsToStun;
        public float stunDuration;
    }

    [Serializable]
    public class TowerStatDef
    {
        public TowerKind kind;
        public string displayName;
        public int buildCost;
        public float baseDamage;
        public float fireRate;
        public float rangeNorm;
        public float blastRadiusNorm;
        public int level2Cost;
        public float level2DamageMult;
        public int level3Cost;
        public float level3BlastMult;
        public float level3Knockback;
        public bool level3Pierce;
    }

    [Serializable]
    public class WaveEntry
    {
        public EnemyKind kind;
        public int count;
    }

    [Serializable]
    public class WaveDef
    {
        public int waveNumber;
        public string label;
        public float spawnIntervalMin = 0.7f;
        public float spawnIntervalMax = 1.2f;
        public List<WaveEntry> entries = new List<WaveEntry>();
    }

    [Serializable]
    public class UpgradeCardDef
    {
        public UpgradeCardId id;
        public string title;
        public string description;
        public int cost;
        public int maxPurchasesPerMatch = 2;
        public float value;
    }

    [Serializable]
    public class GameConfigData
    {
        public float heroBaseDamage = 100f;
        public float greatDamageMult = 1.5f;
        public float goodDamageMult = 1.0f;
        public float missDamageMult = 0.5f;
        public float rhythmCycleSeconds = 0.65f;
        public float greatWindowMs = 90f;
        public float goodWindowMs = 210f;
        public float inputBufferMs = 45f;
        public float missOverheatSeconds = 0.4f;

        public float baseWallMaxHp = 5000f;
        public int startBattleGold = 150;
        public int earlyStartBonusGold = 40;
        public int repairCost = 200;
        public float repairAmount = 800f;
        public int maxRepairsPerWave = 2;
        public float betweenWaveSeconds = 8f;
        public int maxAliveEnemies = 30;
        public int maxBullets = 120;
        public int maxFx = 25;
        public int maxParticles = 150;

        public int ultimateBaseCost = 50;
        public int ultimateDiscountedCost = 40;
        public float ultimateDamage = 420f;

        public List<EnemyStatDef> enemies = new List<EnemyStatDef>();
        public List<TowerStatDef> towers = new List<TowerStatDef>();
        public List<WaveDef> waves = new List<WaveDef>();
        public List<UpgradeCardDef> upgradeCards = new List<UpgradeCardDef>();

        public EnemyStatDef GetEnemy(EnemyKind kind)
        {
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i].kind == kind) return enemies[i];
            return enemies[0];
        }

        public TowerStatDef GetTower(TowerKind kind)
        {
            for (int i = 0; i < towers.Count; i++)
                if (towers[i].kind == kind) return towers[i];
            return towers[0];
        }

        public static GameConfigData CreateDefault()
        {
            var cfg = new GameConfigData();

            cfg.enemies = new List<EnemyStatDef>
            {
                new EnemyStatDef
                {
                    kind = EnemyKind.Normal,
                    displayName = "Quái thường",
                    maxHp = 280f,
                    moveSpeed = 1.15f,
                    wallDamage = 75f,
                    attackInterval = 1.1f,
                    goldReward = 16
                },
                new EnemyStatDef
                {
                    kind = EnemyKind.Fast,
                    displayName = "Quái nhanh",
                    maxHp = 180f,
                    moveSpeed = 1.95f,
                    wallDamage = 65f,
                    attackInterval = 0.85f,
                    goldReward = 18
                },
                new EnemyStatDef
                {
                    kind = EnemyKind.Armor,
                    displayName = "Quái giáp",
                    maxHp = 820f,
                    moveSpeed = 0.78f,
                    wallDamage = 120f,
                    attackInterval = 1.35f,
                    goldReward = 32,
                    towerDamageMultiplier = 0.65f
                },
                new EnemyStatDef
                {
                    kind = EnemyKind.Shield,
                    displayName = "Quái khiên",
                    maxHp = 460f,
                    moveSpeed = 0.95f,
                    wallDamage = 105f,
                    attackInterval = 1.2f,
                    goldReward = 35,
                    requiresGreatForShield = true
                },
                new EnemyStatDef
                {
                    kind = EnemyKind.Explosive,
                    displayName = "Quái nổ",
                    maxHp = 240f,
                    moveSpeed = 1.25f,
                    wallDamage = 160f,
                    attackInterval = 1.0f,
                    goldReward = 26,
                    explodesOnGreatKill = true,
                    explosionDamage = 240f,
                    explosionRadiusNorm = 0.18f
                },
                new EnemyStatDef
                {
                    kind = EnemyKind.Boss,
                    displayName = "Boss Rồng Tối",
                    maxHp = 7500f,
                    moveSpeed = 0.52f,
                    wallDamage = 280f,
                    attackInterval = 1.5f,
                    goldReward = 250,
                    weakpointGreatMultiplier = 2.0f,
                    weakpointHitsToStun = 3,
                    stunDuration = 2.0f
                }
            };

            cfg.towers = new List<TowerStatDef>
            {
                new TowerStatDef
                {
                    kind = TowerKind.MachineGun,
                    displayName = "Tháp Súng Máy",
                    buildCost = 200,
                    baseDamage = 18f,
                    fireRate = 5.0f,
                    rangeNorm = 0.55f,
                    blastRadiusNorm = 0f,
                    level2Cost = 180,
                    level2DamageMult = 1.35f,
                    level3Cost = 300,
                    level3Pierce = true
                },
                new TowerStatDef
                {
                    kind = TowerKind.Cannon,
                    displayName = "Tháp Pháo Nổ",
                    buildCost = 260,
                    baseDamage = 90f,
                    fireRate = 0.8f,
                    rangeNorm = 0.65f,
                    blastRadiusNorm = 0.12f,
                    level2Cost = 260,
                    level2DamageMult = 1.35f,
                    level3Cost = 420,
                    level3BlastMult = 1.30f,
                    level3Knockback = 0.08f
                }
            };

            cfg.waves = new List<WaveDef>
            {
                new WaveDef
                {
                    waveNumber = 1,
                    label = "Đợt 1 - Làm quen nhịp",
                    spawnIntervalMin = 0.65f,
                    spawnIntervalMax = 0.95f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 2,
                    label = "Đợt 2 - Quái nhanh tràn lên",
                    spawnIntervalMin = 0.55f,
                    spawnIntervalMax = 0.82f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 12 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 10 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 3,
                    label = "Đợt 3 - Giáp & Khiên",
                    spawnIntervalMin = 0.58f,
                    spawnIntervalMax = 0.85f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 10 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 6 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 5 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 4,
                    label = "Đợt 4 - Nổ dây chuyền",
                    spawnIntervalMin = 0.52f,
                    spawnIntervalMax = 0.80f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Fast, count = 12 },
                        new WaveEntry { kind = EnemyKind.Explosive, count = 8 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 5 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 5,
                    label = "Đợt 5 - Hỗn hợp đông",
                    spawnIntervalMin = 0.45f,
                    spawnIntervalMax = 0.70f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 10 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 6 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 5 },
                        new WaveEntry { kind = EnemyKind.Explosive, count = 5 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 6,
                    label = "Đợt 6 - Boss Rồng Tối",
                    spawnIntervalMin = 0.60f,
                    spawnIntervalMax = 0.90f,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Boss, count = 1 },
                        new WaveEntry { kind = EnemyKind.Normal, count = 10 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 6 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 3 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 3 }
                    }
                }
            };

            cfg.upgradeCards = new List<UpgradeCardDef>
            {
                new UpgradeCardDef { id = UpgradeCardId.HeroDamage, title = "Sát thương +20%", description = "Tăng sát thương bắn nhịp Hero +20%", cost = 240, value = 0.20f },
                new UpgradeCardDef { id = UpgradeCardId.TowerDamage, title = "Tháp +25%", description = "Tăng sát thương cả 2 tháp +25%", cost = 280, value = 0.25f },
                new UpgradeCardDef { id = UpgradeCardId.WallMaxHp, title = "Máu thành +500", description = "Tăng máu tối đa và hồi ngay 500", cost = 220, value = 500f },
                new UpgradeCardDef { id = UpgradeCardId.DurableChain, title = "Chuỗi bền", description = "Miss chỉ trừ 2 chuỗi thay vì 3", cost = 300, value = 2f },
                new UpgradeCardDef { id = UpgradeCardId.UltimateDiscount, title = "Tối đa nhanh", description = "Kỹ năng tối đa tiêu 40 chuỗi thay 50", cost = 340, value = 40f }
            };

            return cfg;
        }
    }
}
