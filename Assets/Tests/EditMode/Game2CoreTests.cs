using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game2.Core;
using Game2.Gameplay;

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

        [Test]
        public void CombatRules_EngageZone_BlocksTargetsBelowHudThreshold()
        {
            const float engageMinY = -3.75f;
            Assert.IsFalse(CombatRules.IsTargetInEngageZone(-6.8f, engageMinY));
            Assert.IsFalse(CombatRules.IsTargetInEngageZone(-4.5f, engageMinY));
            Assert.IsFalse(CombatRules.IsTargetInEngageZone(-3.76f, engageMinY));
            Assert.IsTrue(CombatRules.IsTargetInEngageZone(-3.75f, engageMinY));
            Assert.IsTrue(CombatRules.IsTargetInEngageZone(0.0f, engageMinY));
            Assert.IsTrue(CombatRules.IsTargetInEngageZone(3.2f, engageMinY));
        }

        [Test]
        public void Economy_Wave1RealGold_CanAffordAtLeastOneCard_CannotBuyAllThree()
        {
            var cfg = GameConfigData.CreateDefault();
            var wave1 = cfg.waves[0];
            int earned = 0;
            for (int i = 0; i < wave1.entries.Count; i++)
            {
                var def = cfg.GetEnemy(wave1.entries[i].kind);
                earned += def.goldReward * wave1.entries[i].count;
            }
            int goldAfterWave1 = cfg.startBattleGold + earned;

            var purchases = new System.Collections.Generic.Dictionary<UpgradeCardId, int>();
            var offers = UpgradeOfferRules.BuildThreeOffers(cfg, purchases, 1, TowerKind.MachineGun, 0, TowerKind.None, cfg.baseWallMaxHp, cfg.baseWallMaxHp, 0);
            Assert.AreEqual(3, offers.Count);

            int affordableCount = 0;
            int totalCostAllThree = 0;
            for (int i = 0; i < offers.Count; i++)
            {
                if (goldAfterWave1 >= offers[i].Cost) affordableCount++;
                totalCostAllThree += offers[i].Cost;
            }

            Assert.GreaterOrEqual(affordableCount, 1, $"Wave 1 gold ({goldAfterWave1}) must buy at least 1 card");
            Assert.Less(goldAfterWave1, totalCostAllThree, $"Wave 1 gold ({goldAfterWave1}) must not buy all 3 cards ({totalCostAllThree})");
        }

        [Test]
        public void WaveConfig_SixWaves_HaveEscalatingEnemyPressure()
        {
            var cfg = GameConfigData.CreateDefault();
            Assert.AreEqual(6, cfg.waves.Count);

            int[] totals = new int[6];
            for (int w = 0; w < 6; w++)
            {
                int sum = 0;
                for (int i = 0; i < cfg.waves[w].entries.Count; i++)
                    sum += cfg.waves[w].entries[i].count;
                totals[w] = sum;
            }

            Assert.Greater(totals[1], totals[0], "Wave 2 should have more enemies than Wave 1");
            Assert.GreaterOrEqual(totals[4], 30, "Wave 5 should deliver high horde pressure");
            Assert.AreEqual(EnemyKind.Boss, cfg.waves[5].entries[0].kind, "Wave 6 must lead with Boss");
            Assert.GreaterOrEqual(cfg.GetEnemy(EnemyKind.Boss).maxHp, 6000f, "Boss HP should survive long enough for telegraph & stun");
        }

        [Test]
        public void CombatRules_SoftSeparation_PushesOverlappingUnitsWithoutExceedingBounds()
        {
            bool separated = CombatRules.ComputeSoftSeparationDelta(
                0.0f, 0.0f, 0.1f, 0.05f, 0.78f, 0.62f, 0.06f, out float px, out float py);
            Assert.IsTrue(separated);
            Assert.Less(px, 0f, "Unit A left of B should be pushed further left");
            float mag = UnityEngine.Mathf.Sqrt(px * px + py * py);
            Assert.LessOrEqual(mag, 0.0605f, "Push magnitude must respect maxStep bound");

            bool farApart = CombatRules.ComputeSoftSeparationDelta(
                0.0f, 0.0f, 2.0f, 0.0f, 0.78f, 0.62f, 0.06f, out float fx, out float fy);
            Assert.IsFalse(farApart);
            Assert.AreEqual(0f, fx);
            Assert.AreEqual(0f, fy);
        }

        [Test]
        public void SafeAreaMath_CutoutAndGestureBar_KeepsTopAndBottomUiInsideSafeRegion()
        {
            // POCO X7: 1220x2712, top cutout height 130px (y=2582..2712 in Unity bottom-left), bottom gesture bar 46px
            const int w = 1220;
            const int h = 2712;
            var safe = new Rect(0f, 46f, w, h - 130f - 46f);
            var cutouts = new[] { new Rect(577f, h - 130f, 66f, 130f) };

            SafeAreaMath.ComputeNormalizedAnchors(w, h, safe, cutouts, false, out Vector2 aMin, out Vector2 aMax);
            Assert.LessOrEqual(aMax.y, (h - 130f) / (float)h + 0.0005f, "Top anchor must clear 130px punch-hole cutout");
            Assert.GreaterOrEqual(aMin.y, 46f / (float)h - 0.0005f, "Bottom anchor must clear 46px gesture bar");
            Assert.GreaterOrEqual(aMin.x, 0f);
            Assert.LessOrEqual(aMax.x, 1f);

            // Cutout-only fallback (when OS reports full-screen safeArea)
            SafeAreaMath.ComputeNormalizedAnchors(w, h, new Rect(0f, 0f, w, h), cutouts, false, out Vector2 cMin, out Vector2 cMax);
            Assert.LessOrEqual(cMax.y, (h - 130f) / (float)h + 0.0005f, "Cutout fallback must still clamp top anchor below punch-hole");
            Assert.GreaterOrEqual(cMin.y, 0.026f, "Tall portrait minimum bottom inset should apply");

            // Check 9:16, 9:19.5, 9:20
            SafeAreaMath.ComputeNormalizedAnchors(1080, 1920, new Rect(0, 0, 1080, 1920), null, false, out Vector2 min16, out Vector2 max16);
            SafeAreaMath.ComputeNormalizedAnchors(1080, 2340, new Rect(0, 0, 1080, 2340), null, false, out Vector2 min195, out Vector2 max195);
            SafeAreaMath.ComputeNormalizedAnchors(1080, 2400, new Rect(0, 0, 1080, 2400), null, false, out Vector2 min20, out Vector2 max20);
            Assert.GreaterOrEqual(max16.y, 0.99f);
            Assert.LessOrEqual(max195.y, 0.965f);
            Assert.LessOrEqual(max20.y, 0.965f);
            Assert.GreaterOrEqual(min195.y, 0.025f);
            Assert.GreaterOrEqual(min20.y, 0.025f);
            Assert.GreaterOrEqual(min16.y, 0.009f);
        }

        [Test]
        public void WallDangerWarning_OnlyActiveBelowThreshold_AndResetsOnReplay()
        {
            const float maxHp = 5000f;
            Assert.IsTrue(CombatRules.IsWallDangerActive(0f, maxHp));
            Assert.IsTrue(CombatRules.IsWallDangerActive(1325f, maxHp));
            Assert.IsTrue(CombatRules.IsWallDangerActive(1750f, maxHp)); // exact 35%
            Assert.IsFalse(CombatRules.IsWallDangerActive(1751f, maxHp));
            Assert.IsFalse(CombatRules.IsWallDangerActive(3275f, maxHp));
            Assert.IsFalse(CombatRules.IsWallDangerActive(3500f, maxHp));
            Assert.IsFalse(CombatRules.IsWallDangerActive(4925f, maxHp));
            Assert.IsFalse(CombatRules.IsWallDangerActive(5000f, maxHp));

            GameObject root = null;
            GameObject canvasGo = null;
            try
            {
                root = new GameObject("TestGM");
                var gm = root.AddComponent<Game2GameManager>();
                var bf = root.AddComponent<Game2Battlefield>();
                var catalog = ScriptableObject.CreateInstance<Game2SpriteCatalog>();
                gm.SpriteCatalog = catalog;
                gm.Battlefield = bf;
                InvokePrivate(gm, "LoadConfigAndSave");
                SetPropertyBacking(gm, "Chain", new ChainSystem());
                SetPropertyBacking(gm, "Rhythm", new RhythmJudge());

                canvasGo = new GameObject("TestCanvas", typeof(Canvas));
                var ui = canvasGo.AddComponent<Game2UIController>();
                ui.GM = gm;
                ui.Catalog = catalog;
                ui.BuildUI();

                var dangerBadge = FindChildRecursive(canvasGo.transform, "WallDangerBadge");
                Assert.IsNotNull(dangerBadge);
                var warnImg = FindChildRecursive(canvasGo.transform, "WarnBorder")?.GetComponent<Image>();
                Assert.IsNotNull(warnImg);

                // Simulate low HP in Battle -> banner ON
                SetPropertyBacking(gm, "WallMaxHp", maxHp);
                SetPropertyBacking(gm, "WallHp", 1325f);
                SetPropertyBacking(gm, "CurrentState", GameScreenState.Battle);
                InvokePrivate(ui, "OnStateChanged", GameScreenState.Battle);
                Assert.IsTrue(dangerBadge.gameObject.activeSelf);
                Assert.Greater(warnImg.color.a, 0f);

                // Defeat -> Chơi lại (HP back to 3500 then 3275) -> banner OFF
                SetPropertyBacking(gm, "CurrentState", GameScreenState.Defeat);
                InvokePrivate(ui, "OnStateChanged", GameScreenState.Defeat);
                SetPropertyBacking(gm, "WallHp", 3500f);
                SetPropertyBacking(gm, "CurrentState", GameScreenState.Battle);
                InvokePrivate(ui, "OnStateChanged", GameScreenState.Battle);
                Assert.IsFalse(dangerBadge.gameObject.activeSelf);
                Assert.AreEqual(0f, warnImg.color.a, 0.001f);

                SetPropertyBacking(gm, "WallHp", 3275f);
                ui.RefreshCurrentView();
                Assert.IsFalse(dangerBadge.gameObject.activeSelf);

                // Pause -> Chơi lại -> banner OFF
                SetPropertyBacking(gm, "WallHp", 1000f);
                ui.RefreshCurrentView();
                Assert.IsTrue(dangerBadge.gameObject.activeSelf);
                SetPropertyBacking(gm, "CurrentState", GameScreenState.Pause);
                InvokePrivate(ui, "OnStateChanged", GameScreenState.Pause);
                SetPropertyBacking(gm, "WallHp", 5000f);
                SetPropertyBacking(gm, "CurrentState", GameScreenState.Battle);
                InvokePrivate(ui, "OnStateChanged", GameScreenState.Battle);
                Assert.IsFalse(dangerBadge.gameObject.activeSelf);
                Assert.AreEqual(0f, warnImg.color.a, 0.001f);

                Object.DestroyImmediate(catalog);
            }
            finally
            {
                if (canvasGo != null) Object.DestroyImmediate(canvasGo);
                if (root != null) Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ChapterMapButton_UnifiedHitbox_CoversIconAndLabelWithoutOverlappingPlay()
        {
            GameObject root = null;
            GameObject canvasGo = null;
            Game2SpriteCatalog catalog = null;
            try
            {
                catalog = ScriptableObject.CreateInstance<Game2SpriteCatalog>();
                root = new GameObject("TestGM");
                var gm = root.AddComponent<Game2GameManager>();
                gm.SpriteCatalog = catalog;
                InvokePrivate(gm, "LoadConfigAndSave");

                canvasGo = new GameObject("TestCanvas", typeof(Canvas));
                var ui = canvasGo.AddComponent<Game2UIController>();
                ui.GM = gm;
                ui.Catalog = catalog;
                ui.BuildUI();

                var lobby = FindChildRecursive(canvasGo.transform, "LobbyScreen");
                Assert.IsNotNull(lobby);
                var btnChapter = lobby.Find("BtnChapter")?.GetComponent<RectTransform>();
                var btnGift = lobby.Find("BtnGift")?.GetComponent<RectTransform>();
                var btnPlay = lobby.Find("BtnPlay")?.GetComponent<RectTransform>();
                Assert.IsNotNull(btnChapter);
                Assert.IsNotNull(btnChapter.GetComponent<Button>());
                Assert.IsNotNull(btnGift);
                Assert.IsNotNull(btnPlay);

                var icon = btnChapter.Find("ChapterIcon")?.GetComponent<Image>();
                var lblBg = btnChapter.Find("LblChapter_Bg")?.GetComponent<Image>();
                var lblTxt = lblBg != null ? lblBg.GetComponentInChildren<TMP_Text>() : null;
                Assert.IsNotNull(icon, "ChapterIcon must be a child of BtnChapter");
                Assert.IsNotNull(lblBg, "LblChapter_Bg must be a child of BtnChapter");
                Assert.IsNotNull(lblTxt);
                Assert.AreEqual("CHƯƠNG MAP", lblTxt.text);

                // Children must NOT steal raycasts from the unified button.
                Assert.IsFalse(icon.raycastTarget);
                Assert.IsFalse(lblBg.raycastTarget);
                Assert.IsFalse(lblTxt.raycastTarget);

                // Confirm BtnChapter covers full label bottom (0.390) through icon top (0.548) and does not overlap BtnGift or BtnPlay
                Assert.LessOrEqual(btnChapter.anchorMin.y, 0.391f);
                Assert.GreaterOrEqual(btnChapter.anchorMax.y, 0.547f);
                Assert.Greater(btnChapter.anchorMin.y, btnGift.anchorMax.y, "BtnChapter must not overlap BtnGift");
                Assert.Greater(btnChapter.anchorMin.y, btnPlay.anchorMax.y, "BtnChapter must not overlap BtnPlay");
            }
            finally
            {
                if (canvasGo != null) Object.DestroyImmediate(canvasGo);
                if (root != null) Object.DestroyImmediate(root);
                if (catalog != null) Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void Autoplay_DisabledByDefault_WhenNoFlagProvided()
        {
            Assert.IsFalse(AutoplayLaunchConfig.Disabled.Enabled);
            Assert.IsFalse(AutoplayLaunchConfig.ParseFromFlags(false, "realistic", 123).Enabled);
            var detected = Game2AutoplayDriver.DetectLaunchConfig();
            Assert.IsFalse(detected.Enabled, "Autoplay must stay OFF by default in normal runs");
        }

        [Test]
        public void Autoplay_MemoryOnlySaveIsolation_DoesNotOverwriteRealSaveFile()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "game2_isolation_test");
            Directory.CreateDirectory(tmpDir);
            string realPath = Path.Combine(tmpDir, "real_save.json");
            var realData = new GameSaveData { goldBlue = 777, diamond = 88, stage1Stars = 2, bestChain = 41 };
            SaveService.Save(realData, realPath);
            string originalContent = File.ReadAllText(realPath);

            string defaultPath = SaveService.GetDefaultPath();
            bool defaultExisted = File.Exists(defaultPath);
            string defaultOriginal = defaultExisted ? File.ReadAllText(defaultPath) : null;

            try
            {
                SaveService.EnableMemoryOnlyTestProfile(new GameSaveData { goldBlue = 1200, diamond = 120 });
                Assert.IsTrue(SaveService.IsMemoryOnlyTestProfile);

                var loaded = SaveService.Load();
                loaded.goldBlue = 9999;
                loaded.diamond = 555;
                loaded.bestChain = 123;
                SaveService.Save(loaded);

                var reloaded = SaveService.Load();
                Assert.AreEqual(9999, reloaded.goldBlue);
                Assert.AreEqual(123, reloaded.bestChain);

                // Disk save files must be untouched
                Assert.AreEqual(originalContent, File.ReadAllText(realPath));
                if (defaultExisted)
                    Assert.AreEqual(defaultOriginal, File.ReadAllText(defaultPath));
                else
                    Assert.IsFalse(File.Exists(defaultPath), "Memory-only autoplay must not create default save file");
            }
            finally
            {
                SaveService.DisableMemoryOnlyTestProfile();
                Assert.IsFalse(SaveService.IsMemoryOnlyTestProfile);
                if (File.Exists(realPath)) File.Delete(realPath);
            }
        }

        [Test]
        public void Autoplay_SeededRealisticBot_IsDeterministic_AndMatchesGradeRates()
        {
            const int n = 500;
            var botA = new AutoplayPolicy(AutoplayPolicy.DefaultSeed, "realistic");
            var botB = new AutoplayPolicy(AutoplayPolicy.DefaultSeed, "realistic");

            int great = 0, good = 0, miss = 0;
            var judge = new RhythmJudge(cycleSeconds: 0.65f, greatWindowMs: 90f, goodWindowMs: 210f);
            judge.Reset(0.0);

            for (int i = 0; i < n; i++)
            {
                var gA = botA.SampleNextGrade(false);
                var gB = botB.SampleNextGrade(false);
                Assert.AreEqual(gA, gB, $"Seeded sequence diverged at cycle {i}");

                double offA = botA.GetTapOffsetSeconds(gA);
                double offB = botB.GetTapOffsetSeconds(gB);
                Assert.AreEqual(offA, offB, 1e-9);

                var judged = RhythmJudge.GradeFromDeltaMs((float)(offA * 1000.0));
                Assert.AreEqual(gA, judged, $"Offset {offA * 1000.0:0.0}ms must grade as {gA}");

                if (gA == RhythmGrade.Great) great++;
                else if (gA == RhythmGrade.Good) good++;
                else miss++;
            }

            float greatPct = 100f * great / n;
            float goodPct = 100f * good / n;
            float missPct = 100f * miss / n;
            Assert.That(greatPct, Is.InRange(80f, 88f), $"Great%={greatPct:0.0}% outside 80-88%");
            Assert.That(goodPct, Is.InRange(10f, 17f), $"Good%={goodPct:0.0}% outside 10-17%");
            Assert.That(missPct, Is.InRange(2f, 4f), $"Miss%={missPct:0.0}% outside 2-4%");
        }

        [Test]
        public void Autoplay_UpgradeSelection_NeverExceedsGold_AndPrioritizesMissingTower()
        {
            var cfg = GameConfigData.CreateDefault();
            var purchases = new System.Collections.Generic.Dictionary<UpgradeCardId, int>();
            var offers = UpgradeOfferRules.BuildThreeOffers(cfg, purchases, 1, TowerKind.MachineGun, 0, TowerKind.None, 5000f, 5000f, 0);

            Assert.AreEqual(-1, AutoplayPolicy.SelectBestUpgradeIndex(offers, 0, 1f), "Cannot buy anything with 0 gold");

            int pick260 = AutoplayPolicy.SelectBestUpgradeIndex(offers, 260, 1f);
            Assert.GreaterOrEqual(pick260, 0);
            Assert.AreEqual(TowerKind.Cannon, offers[pick260].TowerKind, "Should prioritize building missing Cannon tower");
            Assert.LessOrEqual(offers[pick260].Cost, 260);

            int pick240 = AutoplayPolicy.SelectBestUpgradeIndex(offers, 240, 1f);
            Assert.GreaterOrEqual(pick240, 0);
            Assert.AreEqual(BetweenWaveOfferKind.HeroCard, offers[pick240].Kind, "When Cannon is too expensive, should buy affordable HeroDamage");
            Assert.LessOrEqual(offers[pick240].Cost, 240);

            // Low HP repair priority
            var lowHpOffers = UpgradeOfferRules.BuildThreeOffers(cfg, purchases, 1, TowerKind.MachineGun, 1, TowerKind.Cannon, 2000f, 5000f, 0);
            int pickRepair = AutoplayPolicy.SelectBestUpgradeIndex(lowHpOffers, 500, 0.40f);
            Assert.GreaterOrEqual(pickRepair, 0);
            Assert.AreEqual(BetweenWaveOfferKind.WallRepair, lowHpOffers[pickRepair].Kind);

            // Ultimate gating
            Assert.IsFalse(AutoplayPolicy.ShouldCastUltimate(false, 10, true, 0.2f));
            Assert.IsFalse(AutoplayPolicy.ShouldCastUltimate(true, 0, true, 0.2f));
            Assert.IsFalse(AutoplayPolicy.ShouldCastUltimate(true, 3, false, 0.9f));
            Assert.IsTrue(AutoplayPolicy.ShouldCastUltimate(true, 6, false, 0.9f));
            Assert.IsTrue(AutoplayPolicy.ShouldCastUltimate(true, 2, true, 0.9f));
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(mi, $"Method {methodName} not found on {target.GetType().Name}");
            mi.Invoke(target, args);
        }

        private static void SetPropertyBacking(object target, string propName, object value)
        {
            var fi = target.GetType().GetField($"<{propName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(fi, $"Backing field for {propName} not found on {target.GetType().Name}");
            fi.SetValue(target, value);
        }
    }
}
