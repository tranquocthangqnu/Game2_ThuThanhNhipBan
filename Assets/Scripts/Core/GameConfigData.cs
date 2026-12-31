using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game2.Core
{
    public enum EnemyKind
    {
        Normal = 0,
        Fast = 1,
        Armor = 2,
        Shield = 3,
        Explosive = 4,
        Boss = 5,
        Webber = 6,
        Jammer = 7,
        RhythmArmor = 8,
        Drummer = 9,
        CountdownBomb = 10
    }

    public enum EnemyAffix
    {
        None = 0,
        BulletMagnet = 1,
        RhythmArmor = 2,
        HasteAura = 3,
        MissPunish = 4,
        BeatJam = 5,
        SplitSwarm = 6
    }

    public enum TowerKind
    {
        None = 0,
        MachineGun = 1,
        Cannon = 2,
        Ice = 3,
        Lightning = 4
    }

    public enum CardTag
    {
        None = 0,
        Lightning = 1,
        Explosion = 2,
        Rhythm = 3,
        Wall = 4
    }

    public enum StageKind
    {
        Main = 0,
        Special = 1,
        Boss = 2
    }

    public enum UpgradeCardId
    {
        HeroDamage = 0,
        TowerDamage = 1,
        WallMaxHp = 2,
        DurableChain = 3,
        UltimateDiscount = 4,
        // Đợt A rule-breakers, tag cards & pact cards
        PrecisionBlade = 5,     // Narrow Great (-15ms), +45% dmg
        AllOrNothing = 6,       // Removes Good (turns into Miss), Great +3 chain
        OverheatNova = 7,       // Overheat releases fire nova blast
        ChainAnchor = 8,        // Miss retains +1 extra chain & blocks 1 tier drop
        ExtendedFever = 9,      // Fever triggers at 10 Greats & +20% gold
        PactBloodFire = 10,     // 0g pact: +45% dmg, -20% Max Wall HP
        PactOverclock = 11,     // 0g pact: +30% tower rate, Miss hurts wall 60 HP
        IceNovaCard = 12,       // Tag: Wall/Ice — stronger freeze shatter
        LightningStormCard = 13,// Tag: Lightning — +1 chain bounce
        BlastWaveCard = 14,     // Tag: Explosion — +30% blast damage
        FortressRepairCard = 15 // Tag: Wall — repair + shield regen
    }

    [Serializable]
    public class EnemyStatDef
    {
        public string enemyId;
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
        public bool websTower;
        public bool jamsRhythm;
        public bool rhythmArmorOnlyGreat;
        public bool hasteDrummer;
        public int countdownBeats;
    }

    [Serializable]
    public class TowerStatDef
    {
        public string towerId;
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
        public float slowFactor;
        public int hitsToFreeze;
        public int lightningBounces;
    }

    [Serializable]
    public class WaveEntry
    {
        public EnemyKind kind;
        public int count;
        public bool isElite;
        public bool isChieftain;
        public EnemyAffix affix1;
        public EnemyAffix affix2;
    }

    [Serializable]
    public class WaveDef
    {
        public int waveNumber;
        public string label;
        public float spawnIntervalMin = 0.7f;
        public float spawnIntervalMax = 1.2f;
        public float goldWeight = 1f;
        public int waveClearBonus = 0;
        public List<WaveEntry> entries = new List<WaveEntry>();
    }

    [Serializable]
    public class UpgradeCardDef
    {
        public UpgradeCardId id;
        public string cardId;
        public CardTag tag = CardTag.None;
        public bool isRuleBreaker;
        public bool isPact;
        public string downsideText = "";
        public string title;
        public string description;
        public int cost;
        public int maxPurchasesPerMatch = 2;
        public float value;
    }

    [Serializable]
    public class StageMetaDef
    {
        public string stageId;
        public int chapterIndex; // 1..10
        public int stageNumber;  // 1..12
        public StageKind kind;
        public string title;
        public float bpm;
        public float rhythmCycleSeconds;
        public int goldBudget;
        public bool playableInBuild;
        public string musicTrackId;
    }

    [Serializable]
    public class ChapterMetaDef
    {
        public string chapterId;
        public int chapterIndex; // 1..10
        public string title;
        public string themeId;
        public string mechanicSummary;
        public string musicTrackId;
        public bool playableInBuild;
        public List<StageMetaDef> stages = new List<StageMetaDef>();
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
        public int startBattleGold = 180;
        public int totalStageGoldBudget = 3200;
        public int earlyStartBonusGold = 25;
        public int repairCost = 200;
        public float repairAmount = 800f;
        public int maxRepairsPerWave = 2;
        public float betweenWaveSeconds = 8f;
        public int maxAliveEnemies = 32;
        public int maxBullets = 120;
        public int maxFx = 25;
        public int maxParticles = 150;

        public int ultimateBaseCost = 50;
        public int ultimateDiscountedCost = 40;
        public float ultimateDamage = 480f;

        public List<EnemyStatDef> enemies = new List<EnemyStatDef>();
        public List<TowerStatDef> towers = new List<TowerStatDef>();
        public List<WaveDef> waves = new List<WaveDef>();
        public List<UpgradeCardDef> upgradeCards = new List<UpgradeCardDef>();
        public List<ChapterMetaDef> chapters = new List<ChapterMetaDef>();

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

        public UpgradeCardDef GetCard(UpgradeCardId id)
        {
            for (int i = 0; i < upgradeCards.Count; i++)
                if (upgradeCards[i].id == id) return upgradeCards[i];
            return null;
        }

        public static List<ChapterMetaDef> CreateDefaultChapters10x12()
        {
            var names = new[]
            {
                ("Pháo Đài Đá Xanh", "green_fortress", "Nhịp cơ bản, leo thành, tháp Băng/Sét", 92.3f, "bgm_ch01_fortress"),
                ("Thành Cổ Bão Cát", "sand_citadel", "Độn thổ, bão cát, ảo ảnh hút ngắm", 96f, "bgm_ch02_sand"),
                ("Đập Băng Vĩnh Cửu", "ice_dam", "Làn trượt, đóng băng tháp, thanh nhiệt", 98f, "bgm_ch03_ice"),
                ("Lò Rèn Hắc Nham", "obsidian_forge", "3 cầu sắt, giáp nhịp, quá tải", 102f, "bgm_ch04_forge"),
                ("Rừng Bào Tử Độc", "spore_forest", "Bào tử lan, dây leo bịt tháp", 100f, "bgm_ch05_spore"),
                ("Cảng Bão Biển Sâu", "storm_harbor", "Sóng đẩy, quái bơi/bay, điện dẫn", 104f, "bgm_ch06_harbor"),
                ("Thành Phố Đổ Nát", "ruined_city", "Đường phố nhiều làn, drone sửa", 106f, "bgm_ch07_city"),
                ("Đền Ngoài Hành Tinh", "alien_temple", "Cổng dịch chuyển, trọng lực thấp", 108f, "bgm_ch08_alien"),
                ("Thiên Không Pháo Đài", "sky_bastion", "Gió đổi hướng đạn, đảo nổi", 110f, "bgm_ch09_sky"),
                ("Lõi Hư Không", "void_core", "Nhịp đảo/phách cấm dày, boss tổng hợp", 114f, "bgm_ch10_void")
            };

            var list = new List<ChapterMetaDef>(10);
            for (int c = 0; c < 10; c++)
            {
                var info = names[c];
                int chNum = c + 1;
                var ch = new ChapterMetaDef
                {
                    chapterId = $"ch{chNum:00}",
                    chapterIndex = chNum,
                    title = info.Item1,
                    themeId = info.Item2,
                    mechanicSummary = info.Item3,
                    musicTrackId = info.Item5,
                    playableInBuild = chNum == 1,
                    stages = new List<StageMetaDef>(12)
                };

                for (int s = 1; s <= 12; s++)
                {
                    StageKind kind = s == 11 ? StageKind.Special : (s == 12 ? StageKind.Boss : StageKind.Main);
                    string sTitle = kind == StageKind.Special
                        ? $"Thử thách {chNum}"
                        : (kind == StageKind.Boss ? $"Boss {info.Item1}" : $"Màn {chNum}-{s}");
                    float bpm = info.Item4 + (s - 1) * 0.5f;
                    ch.stages.Add(new StageMetaDef
                    {
                        stageId = $"ch{chNum:00}_s{s:00}",
                        chapterIndex = chNum,
                        stageNumber = s,
                        kind = kind,
                        title = sTitle,
                        bpm = bpm,
                        rhythmCycleSeconds = Mathf.Clamp(60f / bpm, 0.48f, 0.68f),
                        goldBudget = 2800 + chNum * 400 + s * 60,
                        playableInBuild = (chNum == 1 && s == 1),
                        musicTrackId = info.Item5
                    });
                }
                list.Add(ch);
            }
            return list;
        }

        public static GameConfigData CreateDefault()
        {
            var cfg = new GameConfigData();

            cfg.enemies = new List<EnemyStatDef>
            {
                new EnemyStatDef
                {
                    enemyId = "en_normal",
                    kind = EnemyKind.Normal,
                    displayName = "Quái thường",
                    maxHp = 330f,
                    moveSpeed = 1.32f,
                    wallDamage = 36f,
                    attackInterval = 1.22f,
                    goldReward = 8
                },
                new EnemyStatDef
                {
                    enemyId = "en_fast",
                    kind = EnemyKind.Fast,
                    displayName = "Quái nhanh",
                    maxHp = 215f,
                    moveSpeed = 2.18f,
                    wallDamage = 31f,
                    attackInterval = 0.94f,
                    goldReward = 8
                },
                new EnemyStatDef
                {
                    enemyId = "en_armor",
                    kind = EnemyKind.Armor,
                    displayName = "Quái giáp",
                    maxHp = 960f,
                    moveSpeed = 0.90f,
                    wallDamage = 50f,
                    attackInterval = 1.45f,
                    goldReward = 13,
                    towerDamageMultiplier = 0.65f
                },
                new EnemyStatDef
                {
                    enemyId = "en_shield",
                    kind = EnemyKind.Shield,
                    displayName = "Quái khiên",
                    maxHp = 540f,
                    moveSpeed = 1.14f,
                    wallDamage = 45f,
                    attackInterval = 1.30f,
                    goldReward = 14,
                    requiresGreatForShield = true
                },
                new EnemyStatDef
                {
                    enemyId = "en_explosive",
                    kind = EnemyKind.Explosive,
                    displayName = "Quái nổ",
                    maxHp = 260f,
                    moveSpeed = 1.38f,
                    wallDamage = 62f,
                    attackInterval = 1.10f,
                    goldReward = 11,
                    explodesOnGreatKill = true,
                    explosionDamage = 260f,
                    explosionRadiusNorm = 0.19f
                },
                new EnemyStatDef
                {
                    enemyId = "en_boss_dragon",
                    kind = EnemyKind.Boss,
                    displayName = "Boss Rồng Tối",
                    maxHp = 10800f,
                    moveSpeed = 0.58f,
                    wallDamage = 112f,
                    attackInterval = 1.90f,
                    goldReward = 100,
                    towerDamageMultiplier = 0.50f,
                    weakpointGreatMultiplier = 2.0f,
                    weakpointHitsToStun = 3,
                    stunDuration = 2.4f
                },
                new EnemyStatDef
                {
                    enemyId = "en_webber",
                    kind = EnemyKind.Webber,
                    displayName = "Nhện Bịt Tháp",
                    maxHp = 400f,
                    moveSpeed = 1.24f,
                    wallDamage = 34f,
                    attackInterval = 1.35f,
                    goldReward = 14,
                    websTower = true
                },
                new EnemyStatDef
                {
                    enemyId = "en_jammer",
                    kind = EnemyKind.Jammer,
                    displayName = "Quái Nhiễu Nhịp",
                    maxHp = 420f,
                    moveSpeed = 1.06f,
                    wallDamage = 38f,
                    attackInterval = 1.45f,
                    goldReward = 15,
                    jamsRhythm = true
                },
                new EnemyStatDef
                {
                    enemyId = "en_rhythm_armor",
                    kind = EnemyKind.RhythmArmor,
                    displayName = "Giáp Nhịp",
                    maxHp = 750f,
                    moveSpeed = 0.94f,
                    wallDamage = 46f,
                    attackInterval = 1.40f,
                    goldReward = 16,
                    towerDamageMultiplier = 0.45f,
                    rhythmArmorOnlyGreat = true
                },
                new EnemyStatDef
                {
                    enemyId = "en_drummer",
                    kind = EnemyKind.Drummer,
                    displayName = "Quái Trống",
                    maxHp = 500f,
                    moveSpeed = 0.98f,
                    wallDamage = 36f,
                    attackInterval = 1.55f,
                    goldReward = 15,
                    hasteDrummer = true
                },
                new EnemyStatDef
                {
                    enemyId = "en_bomb",
                    kind = EnemyKind.CountdownBomb,
                    displayName = "Bom Đếm Ngược",
                    maxHp = 330f,
                    moveSpeed = 1.22f,
                    wallDamage = 105f,
                    attackInterval = 1.15f,
                    goldReward = 14,
                    explodesOnGreatKill = true,
                    explosionDamage = 320f,
                    explosionRadiusNorm = 0.22f,
                    countdownBeats = 4
                }
            };

            cfg.towers = new List<TowerStatDef>
            {
                new TowerStatDef
                {
                    towerId = "tw_machine",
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
                    towerId = "tw_cannon",
                    kind = TowerKind.Cannon,
                    displayName = "Tháp Pháo Nổ",
                    buildCost = 260,
                    baseDamage = 82f,
                    fireRate = 0.85f,
                    rangeNorm = 0.65f,
                    blastRadiusNorm = 0.13f,
                    level2Cost = 260,
                    level2DamageMult = 1.35f,
                    level3Cost = 430,
                    level3BlastMult = 1.30f,
                    level3Knockback = 0.08f
                },
                new TowerStatDef
                {
                    towerId = "tw_ice",
                    kind = TowerKind.Ice,
                    displayName = "Tháp Băng",
                    buildCost = 230,
                    baseDamage = 30f,
                    fireRate = 1.28f,
                    rangeNorm = 0.62f,
                    blastRadiusNorm = 0.09f,
                    level2Cost = 230,
                    level2DamageMult = 1.35f,
                    level3Cost = 390,
                    level3BlastMult = 1.25f,
                    slowFactor = 0.64f,
                    hitsToFreeze = 4
                },
                new TowerStatDef
                {
                    towerId = "tw_lightning",
                    kind = TowerKind.Lightning,
                    displayName = "Tháp Sét",
                    buildCost = 250,
                    baseDamage = 38f,
                    fireRate = 1.08f,
                    rangeNorm = 0.64f,
                    blastRadiusNorm = 0.0f,
                    level2Cost = 250,
                    level2DamageMult = 1.35f,
                    level3Cost = 420,
                    lightningBounces = 3
                }
            };

            cfg.waves = new List<WaveDef>
            {
                new WaveDef
                {
                    waveNumber = 1,
                    label = "Đợt 1 - Làm quen nhịp",
                    spawnIntervalMin = 0.96f,
                    spawnIntervalMax = 1.26f,
                    goldWeight = 1.00f,
                    waveClearBonus = 20,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 22 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 2,
                    label = "Đợt 2 - Quái nhanh & Phách Cấm",
                    spawnIntervalMin = 0.88f,
                    spawnIntervalMax = 1.18f,
                    goldWeight = 0.86f,
                    waveClearBonus = 20,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 15 },
                        new WaveEntry { kind = EnemyKind.Webber, count = 3 }
                    }
                },
                new WaveDef
                {
                    waveNumber = 3,
                    label = "Đợt 3 - Giáp, Khiên & Giữ-Thả",
                    spawnIntervalMin = 0.82f,
                    spawnIntervalMax = 1.10f,
                    goldWeight = 0.72f,
                    waveClearBonus = 25,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 6 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 8 },
                        new WaveEntry { kind = EnemyKind.RhythmArmor, count = 5 },
                        new WaveEntry { kind = EnemyKind.Jammer, count = 3, isElite = true, affix1 = EnemyAffix.BeatJam }
                    }
                },
                new WaveDef
                {
                    waveNumber = 4,
                    label = "Đợt 4 - Nổ dây chuyền & Bom Parry",
                    spawnIntervalMin = 0.76f,
                    spawnIntervalMax = 1.04f,
                    goldWeight = 0.56f,
                    waveClearBonus = 25,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Fast, count = 16 },
                        new WaveEntry { kind = EnemyKind.Explosive, count = 10 },
                        new WaveEntry { kind = EnemyKind.CountdownBomb, count = 5 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 8 },
                        new WaveEntry { kind = EnemyKind.Webber, count = 3, isElite = true, affix1 = EnemyAffix.MissPunish }
                    }
                },
                new WaveDef
                {
                    waveNumber = 5,
                    label = "Đợt 5 - Hỗn hợp & Thủ Lĩnh",
                    spawnIntervalMin = 0.74f,
                    spawnIntervalMax = 1.00f,
                    goldWeight = 0.46f,
                    waveClearBonus = 30,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 14 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 6 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 7 },
                        new WaveEntry { kind = EnemyKind.Explosive, count = 5 },
                        new WaveEntry { kind = EnemyKind.Drummer, count = 3 },
                        new WaveEntry { kind = EnemyKind.RhythmArmor, count = 2, isChieftain = true, affix1 = EnemyAffix.RhythmArmor, affix2 = EnemyAffix.HasteAura }
                    }
                },
                new WaveDef
                {
                    waveNumber = 6,
                    label = "Đợt 6 - Boss Rồng Tối",
                    spawnIntervalMin = 0.86f,
                    spawnIntervalMax = 1.16f,
                    goldWeight = 0.25f,
                    waveClearBonus = 0,
                    entries = new List<WaveEntry>
                    {
                        new WaveEntry { kind = EnemyKind.Boss, count = 1 },
                        new WaveEntry { kind = EnemyKind.Normal, count = 14 },
                        new WaveEntry { kind = EnemyKind.Fast, count = 12 },
                        new WaveEntry { kind = EnemyKind.Armor, count = 4 },
                        new WaveEntry { kind = EnemyKind.Shield, count = 4 },
                        new WaveEntry { kind = EnemyKind.Webber, count = 2 },
                        new WaveEntry { kind = EnemyKind.CountdownBomb, count = 3 }
                    }
                }
            };

            cfg.upgradeCards = new List<UpgradeCardDef>
            {
                new UpgradeCardDef { id = UpgradeCardId.HeroDamage, cardId = "card_hero_dmg", tag = CardTag.Rhythm, title = "Sát thương +25%", description = "Tăng sát thương bắn nhịp Hero +25%", cost = 240, value = 0.25f },
                new UpgradeCardDef { id = UpgradeCardId.TowerDamage, cardId = "card_tower_dmg", tag = CardTag.Explosion, title = "Tháp +30%", description = "Tăng sát thương cả 2 tháp +30%", cost = 270, value = 0.30f },
                new UpgradeCardDef { id = UpgradeCardId.WallMaxHp, cardId = "card_wall_hp", tag = CardTag.Wall, title = "Máu thành +600", description = "Tăng máu tối đa và hồi ngay 600", cost = 220, value = 600f },
                new UpgradeCardDef { id = UpgradeCardId.DurableChain, cardId = "card_chain_durable", tag = CardTag.Rhythm, title = "Chuỗi bền", description = "Miss chỉ trừ 2 chuỗi thay vì 3", cost = 280, value = 2f },
                new UpgradeCardDef { id = UpgradeCardId.UltimateDiscount, cardId = "card_ult_fast", tag = CardTag.Lightning, title = "Tối đa nhanh", description = "Ultimate cần 80 năng lượng & 40 chuỗi True", cost = 300, value = 40f },

                // Rule-breaker cards (unique max 1 each; max 2 rule-breakers shown/bought per match)
                new UpgradeCardDef { id = UpgradeCardId.PrecisionBlade, cardId = "card_rb_precision", tag = CardTag.Rhythm, isRuleBreaker = true, title = "Lưỡi Chính Xác", description = "Great hẹp còn 75ms nhưng +45% ST", cost = 260, maxPurchasesPerMatch = 1, value = 0.45f },
                new UpgradeCardDef { id = UpgradeCardId.AllOrNothing, cardId = "card_rb_allornothing", tag = CardTag.Rhythm, isRuleBreaker = true, title = "Tất Tay Nhịp", description = "Bỏ Good (thành Miss); Great +3 chuỗi", cost = 220, maxPurchasesPerMatch = 1, value = 3f },
                new UpgradeCardDef { id = UpgradeCardId.OverheatNova, cardId = "card_rb_overheatnova", tag = CardTag.Explosion, isRuleBreaker = true, title = "Quá Nhiệt Nổ", description = "Chạm quá nhiệt phóng sóng lửa đẩy lùi", cost = 240, maxPurchasesPerMatch = 1, value = 380f },
                new UpgradeCardDef { id = UpgradeCardId.ChainAnchor, cardId = "card_rb_chainanchor", tag = CardTag.Wall, isRuleBreaker = true, title = "Neo Chuỗi", description = "Miss giữ lại 1 chuỗi & chặn rớt mốc đầu", cost = 250, maxPurchasesPerMatch = 1, value = 1f },
                new UpgradeCardDef { id = UpgradeCardId.ExtendedFever, cardId = "card_rb_extfever", tag = CardTag.Lightning, isRuleBreaker = true, title = "Fever Bùng Cháy", description = "Chỉ 10 Great bật Fever, +25% vàng Fever", cost = 260, maxPurchasesPerMatch = 1, value = 10f },

                // Pact cards (0g or very low cost, bold RED downside)
                new UpgradeCardDef { id = UpgradeCardId.PactBloodFire, cardId = "card_pact_bloodfire", tag = CardTag.Explosion, isPact = true, title = "Giao Kèo Huyết Hỏa", description = "+45% ST Hero ngay lập tức!", downsideText = "BẤT LỢI: -20% HP Thành tối đa", cost = 0, maxPurchasesPerMatch = 1, value = 0.45f },
                new UpgradeCardDef { id = UpgradeCardId.PactOverclock, cardId = "card_pact_overclock", tag = CardTag.Lightning, isPact = true, title = "Giao Kèo Ép Xung", description = "+30% tốc bắn cả 2 tháp!", downsideText = "BẤT LỢI: Mỗi Miss tự trừ 60 HP Thành", cost = 0, maxPurchasesPerMatch = 1, value = 0.30f },

                // Tag evolution support cards
                new UpgradeCardDef { id = UpgradeCardId.IceNovaCard, cardId = "card_ice_nova", tag = CardTag.Wall, title = "Băng Vỡ Lan", description = "Great vào quái băng nổ thêm +50% lan", cost = 230, maxPurchasesPerMatch = 2, value = 0.50f },
                new UpgradeCardDef { id = UpgradeCardId.LightningStormCard, cardId = "card_light_storm", tag = CardTag.Lightning, title = "Bão Sét", description = "Sét nhảy +1 mục tiêu & +25% ST sét", cost = 250, maxPurchasesPerMatch = 2, value = 1f },
                new UpgradeCardDef { id = UpgradeCardId.BlastWaveCard, cardId = "card_blast_wave", tag = CardTag.Explosion, title = "Sóng Chấn Động", description = "Nổ & Pháo +30% sát thương vùng", cost = 240, maxPurchasesPerMatch = 2, value = 0.30f },
                new UpgradeCardDef { id = UpgradeCardId.FortressRepairCard, cardId = "card_fort_repair", tag = CardTag.Wall, title = "Gia Cố Pháo Đài", description = "Hồi ngay +450 HP & giảm 15% ST nhận", cost = 210, maxPurchasesPerMatch = 2, value = 0.15f }
            };

            cfg.chapters = CreateDefaultChapters10x12();
            return cfg;
        }
    }
}
