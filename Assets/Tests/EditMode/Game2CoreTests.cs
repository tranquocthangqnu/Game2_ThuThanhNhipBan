using System.IO;
using NUnit.Framework;
using Game2.Core;

namespace Game2.Tests
{
    public class Game2CoreTests
    {
        [Test]
        public void RhythmJudge_Grades_Exact_Milliseconds()
        {
            Assert.AreEqual(RhythmGrade.Great, RhythmJudge.GradeFromDeltaMs(0f));
            Assert.AreEqual(RhythmGrade.Great, RhythmJudge.GradeFromDeltaMs(90f));
            Assert.AreEqual(RhythmGrade.Good, RhythmJudge.GradeFromDeltaMs(91f));
            Assert.AreEqual(RhythmGrade.Good, RhythmJudge.GradeFromDeltaMs(210f));
            Assert.AreEqual(RhythmGrade.Miss, RhythmJudge.GradeFromDeltaMs(211f));
        }

        [Test]
        public void RhythmJudge_AntiSpam_OneShotPerCycle()
        {
            var judge = new RhythmJudge(cycleSeconds: 0.65f);
            judge.Reset(0.0);

            var first = judge.JudgeTap(0.02); // Great at cycle 0
            Assert.IsTrue(first.Accepted);
            Assert.AreEqual(RhythmGrade.Great, first.Grade);

            var second = judge.JudgeTap(0.05); // Same cycle 0 -> blocked
            Assert.IsFalse(second.Accepted);
            Assert.AreEqual(RhythmGrade.None, second.Grade);

            var next = judge.JudgeTap(0.65); // Cycle 1 -> accepted
            Assert.IsTrue(next.Accepted);
            Assert.AreEqual(RhythmGrade.Great, next.Grade);
        }

        [Test]
        public void Chain_Miss_SubtractsThree_NotThirtyPercent()
        {
            var chain = new ChainSystem();
            chain.SetChainForTest(50);
            chain.ApplyGrade(RhythmGrade.Miss);
            Assert.AreEqual(47, chain.CurrentChain);
        }

        [Test]
        public void Chain_ThreeConsecutiveMisses_DemotesTier_WithoutWipingChain()
        {
            var chain = new ChainSystem();
            chain.SetChainForTest(50);
            Assert.AreEqual(MilestoneTier.ChainLightning50, chain.ActiveTier);

            chain.ApplyGrade(RhythmGrade.Miss);
            chain.ApplyGrade(RhythmGrade.Miss);
            chain.ApplyGrade(RhythmGrade.Miss);

            Assert.AreEqual(41, chain.CurrentChain);
            Assert.AreEqual(MilestoneTier.Pierce25, chain.ActiveTier);
        }

        [Test]
        public void Chain_Milestones_Expire_And_Milestone10_DoesNotSpeedUpCycle()
        {
            var judge = new RhythmJudge(cycleSeconds: 0.65f);
            var chain = new ChainSystem();
            chain.SetChainForTest(10);

            Assert.AreEqual(MilestoneTier.Ricochet10, chain.ActiveTier);
            Assert.AreEqual(0.65f, judge.CycleSeconds, 0.0001f);

            chain.Tick(5.1f);
            Assert.AreEqual(MilestoneTier.None, chain.ActiveTier);

            chain.SetChainForTest(25);
            Assert.AreEqual(MilestoneTier.Pierce25, chain.ActiveTier);
            chain.Tick(6.1f);
            Assert.AreEqual(MilestoneTier.None, chain.ActiveTier);

            chain.SetChainForTest(50);
            Assert.AreEqual(MilestoneTier.ChainLightning50, chain.ActiveTier);
            chain.Tick(6.1f);
            Assert.AreEqual(MilestoneTier.None, chain.ActiveTier);

            chain.SetChainForTest(100);
            Assert.AreEqual(MilestoneTier.BulletRain100, chain.ActiveTier);
            chain.Tick(4.1f);
            Assert.AreEqual(MilestoneTier.None, chain.ActiveTier);
        }

        [Test]
        public void Chain_Ultimate_ConsumesFifty_OrBlockedIfLower()
        {
            var chain = new ChainSystem();
            chain.SetChainForTest(49);
            Assert.IsFalse(chain.TryConsumeUltimate());
            Assert.AreEqual(49, chain.CurrentChain);

            chain.SetChainForTest(50);
            Assert.IsTrue(chain.TryConsumeUltimate());
            Assert.AreEqual(0, chain.CurrentChain);
        }

        [Test]
        public void ShieldEnemy_OnlyGreatBreaksShield()
        {
            var cfg = GameConfigData.CreateDefault();
            var shieldEnemy = cfg.GetEnemy(EnemyKind.Shield);
            float hp = shieldEnemy.maxHp;
            bool hasShield = true;
            int wp = 0;

            var goodRes = CombatRules.ResolveHeroHit(shieldEnemy, ref hp, ref hasShield, ref wp, 100f, RhythmGrade.Good, false);
            Assert.IsTrue(goodRes.WasBlockedByShield);
            Assert.IsTrue(hasShield);
            Assert.AreEqual(shieldEnemy.maxHp, hp);

            var missRes = CombatRules.ResolveHeroHit(shieldEnemy, ref hp, ref hasShield, ref wp, 100f, RhythmGrade.Miss, false);
            Assert.IsTrue(missRes.WasBlockedByShield);
            Assert.IsTrue(hasShield);

            var towerRes = CombatRules.ResolveTowerHit(shieldEnemy, ref hp, hasShield, 50f);
            Assert.IsTrue(towerRes.WasBlockedByShield);
            Assert.IsTrue(hasShield);

            var greatRes = CombatRules.ResolveHeroHit(shieldEnemy, ref hp, ref hasShield, ref wp, 100f, RhythmGrade.Great, false);
            Assert.IsTrue(greatRes.BrokeShield);
            Assert.IsFalse(hasShield);
        }

        [Test]
        public void ExplosiveEnemy_OnlyGreatKillTriggersChainExplosion()
        {
            var cfg = GameConfigData.CreateDefault();
            var exp = cfg.GetEnemy(EnemyKind.Explosive);

            float hpGood = 100f;
            bool shield = false;
            int wp = 0;
            var goodKill = CombatRules.ResolveHeroHit(exp, ref hpGood, ref shield, ref wp, 100f, RhythmGrade.Good, false);
            Assert.LessOrEqual(hpGood, 0f);
            Assert.IsFalse(goodKill.TriggeredChainExplosion);

            float hpGreat = 100f;
            var greatKill = CombatRules.ResolveHeroHit(exp, ref hpGreat, ref shield, ref wp, 100f, RhythmGrade.Great, false);
            Assert.LessOrEqual(hpGreat, 0f);
            Assert.IsTrue(greatKill.TriggeredChainExplosion);
        }

        [Test]
        public void BossWeakpoint_ThreeGreatHits_TriggerStun()
        {
            var cfg = GameConfigData.CreateDefault();
            var boss = cfg.GetEnemy(EnemyKind.Boss);
            float hp = boss.maxHp;
            bool shield = false;
            int wp = 0;

            var r1 = CombatRules.ResolveHeroHit(boss, ref hp, ref shield, ref wp, 100f, RhythmGrade.Great, true);
            Assert.AreEqual(300f, r1.FinalDamage, 0.01f); // 100 * 1.5 * 2
            Assert.IsFalse(r1.TriggeredBossStun);

            var r2 = CombatRules.ResolveHeroHit(boss, ref hp, ref shield, ref wp, 100f, RhythmGrade.Great, true);
            Assert.IsFalse(r2.TriggeredBossStun);

            var r3 = CombatRules.ResolveHeroHit(boss, ref hp, ref shield, ref wp, 100f, RhythmGrade.Great, true);
            Assert.IsTrue(r3.TriggeredBossStun);
        }

        [Test]
        public void Gold_BuyTower_ExactChecks()
        {
            int gold = 199;
            Assert.IsFalse(CombatRules.TrySpendGold(ref gold, 200));
            Assert.AreEqual(199, gold);

            gold = 200;
            Assert.IsTrue(CombatRules.TrySpendGold(ref gold, 200));
            Assert.AreEqual(0, gold);
        }

        [Test]
        public void WinLoss_Conditions()
        {
            float wallHp = 1f;
            Assert.IsTrue(CombatRules.ApplyWallDamage(ref wallHp, 1f));
            Assert.AreEqual(0f, wallHp);

            Assert.IsFalse(CombatRules.CheckVictory(true, 1, false));
            Assert.IsFalse(CombatRules.CheckVictory(false, 0, true));
            Assert.IsTrue(CombatRules.CheckVictory(true, 0, true));
        }

        [Test]
        public void SaveService_RoundTrip_And_CorruptRecovery()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "game2_save_test");
            Directory.CreateDirectory(tmpDir);
            string path = Path.Combine(tmpDir, "test_save.json");
            string bak = path + ".bak";
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(bak)) File.Delete(bak);

            var data = new GameSaveData
            {
                goldBlue = 999,
                diamond = 45,
                heroLevel = 4,
                gunLevel = 3,
                towerMachineLevel = 2,
                towerCannonLevel = 2,
                wallLevel = 3,
                stage1Stars = 3,
                bestChain = 52,
                music = false,
                sfx = true,
                vibration = false,
                quality = 0,
                rhythmOffsetMs = -25
            };
            SaveService.Save(data, path);

            var loaded = SaveService.Load(path);
            Assert.AreEqual(999, loaded.goldBlue);
            Assert.AreEqual(4, loaded.heroLevel);
            Assert.AreEqual(3, loaded.stage1Stars);
            Assert.AreEqual(52, loaded.bestChain);
            Assert.AreEqual(false, loaded.music);
            Assert.AreEqual(-25, loaded.rhythmOffsetMs);

            // Corrupt file handling
            File.WriteAllText(path, "{ broken json !!!");
            var recovered = SaveService.Load(path);
            Assert.IsNotNull(recovered);
            Assert.IsTrue(File.Exists(bak));
            Assert.AreEqual(1, recovered.version);

            // Cleanup
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(bak)) File.Delete(bak);
        }

        [Test]
        public void RhythmJudge_Overheat_BlocksImmediateRetry_AndExpiresAfter400ms()
        {
            var judge = new RhythmJudge(cycleSeconds: 0.65f, overheatSeconds: 0.4f);
            judge.Reset(0.0);

            var miss = judge.JudgeTap(0.28); // > 210ms from beat 0
            Assert.IsTrue(miss.Accepted);
            Assert.AreEqual(RhythmGrade.Miss, miss.Grade);
            Assert.IsTrue(judge.IsOverheated(0.35));
            Assert.Greater(judge.GetOverheatProgress01(0.35), 0.5f);

            var blocked = judge.JudgeTap(0.60); // still inside 0.4s overheat window
            Assert.IsFalse(blocked.Accepted);

            Assert.IsFalse(judge.IsOverheated(0.69));
            var recovered = judge.JudgeTap(0.69); // cycle 1, +40ms -> Great
            Assert.IsTrue(recovered.Accepted);
            Assert.AreEqual(RhythmGrade.Great, recovered.Grade);
        }

        [Test]
        public void BetweenWaveOffers_AlwaysThreeCards_CoversHeroTowerWall()
        {
            var cfg = GameConfigData.CreateDefault();
            var purchases = new System.Collections.Generic.Dictionary<UpgradeCardId, int>();

            // Fresh state: slot0 Machine Lv1, slot1 empty, full wall
            var offers1 = UpgradeOfferRules.BuildThreeOffers(cfg, purchases, 1, TowerKind.MachineGun, 0, TowerKind.None, 5000f, 5000f, 0);
            Assert.AreEqual(3, offers1.Count);
            Assert.AreEqual(BetweenWaveOfferKind.HeroCard, offers1[0].Kind);
            Assert.AreEqual(BetweenWaveOfferKind.TowerBuildOrUpgrade, offers1[1].Kind);
            Assert.AreEqual(TowerKind.Cannon, offers1[1].TowerKind);
            Assert.AreEqual(BetweenWaveOfferKind.WallCard, offers1[2].Kind);

            // Low wall HP & maxed hero damage card -> still 3 cards (DurableChain + Tower upgrade + Wall repair)
            purchases[UpgradeCardId.HeroDamage] = 2;
            var offers2 = UpgradeOfferRules.BuildThreeOffers(cfg, purchases, 1, TowerKind.MachineGun, 1, TowerKind.Cannon, 2000f, 5000f, 0);
            Assert.AreEqual(3, offers2.Count);
            Assert.AreEqual(BetweenWaveOfferKind.HeroCard, offers2[0].Kind);
            Assert.AreEqual(UpgradeCardId.DurableChain, offers2[0].CardDef.id);
            Assert.AreEqual(BetweenWaveOfferKind.TowerBuildOrUpgrade, offers2[1].Kind);
            Assert.AreEqual(BetweenWaveOfferKind.WallRepair, offers2[2].Kind);
        }

        [Test]
        public void RhythmJudge_DeterministicOffsets_MatchExactWindows()
        {
            var judge = new RhythmJudge(cycleSeconds: 0.65f, greatWindowMs: 90f, goodWindowMs: 210f);
            judge.Reset(0.0);

            var great = judge.JudgeTap(0.65 + 0.020);
            Assert.AreEqual(RhythmGrade.Great, great.Grade);

            var good = judge.JudgeTap(1.30 + 0.140);
            Assert.AreEqual(RhythmGrade.Good, good.Grade);

            var miss = judge.JudgeTap(1.95 + 0.260);
            Assert.AreEqual(RhythmGrade.Miss, miss.Grade);
        }

        [Test]
        public void Chain_ResultStats_TrackBestChainAndGradeCounts()
        {
            var chain = new ChainSystem();
            chain.ApplyGrade(RhythmGrade.Great); // +2 => 2
            chain.ApplyGrade(RhythmGrade.Great); // +2 => 4
            chain.ApplyGrade(RhythmGrade.Good);  // +1 => 5
            chain.ApplyGrade(RhythmGrade.Miss);  // -3 => 2

            Assert.AreEqual(2, chain.CurrentChain);
            Assert.AreEqual(5, chain.BestChain);
            Assert.AreEqual(2, chain.GreatCount);
            Assert.AreEqual(1, chain.GoodCount);
            Assert.AreEqual(1, chain.MissCount);
        }
    }
}
