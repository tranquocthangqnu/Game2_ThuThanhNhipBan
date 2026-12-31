using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Game2.Core;

namespace Game2.Tests
{
    public class Game2DotATests
    {
        [Test]
        public void Calibration_MedianAndStep5Clamp_WorksAcrossRange()
        {
            Assert.AreEqual(-200, RhythmCalibrationMath.ClampStep5(-250));
            Assert.AreEqual(200, RhythmCalibrationMath.ClampStep5(275));
            Assert.AreEqual(15, RhythmCalibrationMath.ClampStep5(13));
            Assert.AreEqual(-35, RhythmCalibrationMath.ClampStep5(-33));

            var samples = new List<float> { 12f, 18f, 20f, 100f, 14f, 16f, -50f, 19f };
            // Sorted: -50, 12, 14, 16, 18, 19, 20, 100 -> median = 17 -> rounded step5 = 15
            Assert.AreEqual(15, RhythmCalibrationMath.ComputeMedianOffsetMs(samples));
        }

        [Test]
        public void DspClock_PauseAccumulates_ZeroDrift()
        {
            var clock = new RhythmDspClock();
            clock.Reset(10.0);
            Assert.AreEqual(0.65, clock.Sample(10.65), 1e-6);

            clock.SetPaused(true, 10.65);
            Assert.AreEqual(0.65, clock.Sample(15.00), 1e-6);
            clock.SetPaused(false, 15.00);

            Assert.AreEqual(1.30, clock.Sample(15.65), 1e-6);
        }

        [Test]
        public void TimingPresets_Default90_210_And_Tight75_180()
        {
            var judge = new RhythmJudge();
            Assert.AreEqual(90f, judge.GreatWindowMs);
            Assert.AreEqual(210f, judge.GoodWindowMs);

            judge.SetTimingPreset(TimingPreset.Tight_75_180);
            Assert.AreEqual(75f, judge.GreatWindowMs);
            Assert.AreEqual(180f, judge.GoodWindowMs);
            Assert.AreEqual(RhythmGrade.Good, RhythmJudge.GradeFromDeltaMs(80f, judge.GreatWindowMs, judge.GoodWindowMs));
            Assert.AreEqual(RhythmGrade.Miss, RhythmJudge.GradeFromDeltaMs(185f, judge.GreatWindowMs, judge.GoodWindowMs));
        }

        [Test]
        public void SpecialBeats_Forbidden_HoldBuffer_ParrySingleSlot()
        {
            var sched = new RhythmBeatScheduler();
            sched.EnsurePlanned(currentWaveIndex: 0, fromCycle: 1, lookAhead: 20);
            for (int c = 1; c <= 20; c++)
                Assert.AreEqual(BeatNoteKind.Normal, sched.GetNoteKind(c), "Wave 1 must have Normal beats only");

            sched.Reset();
            sched.EnsurePlanned(currentWaveIndex: 2, fromCycle: 1, lookAhead: 30);
            int forbCount = 0, holdCount = 0;
            for (int c = 1; c <= 30; c++)
            {
                var k = sched.GetNoteKind(c);
                if (k == BeatNoteKind.Forbidden)
                {
                    forbCount++;
                    Assert.AreNotEqual(BeatNoteKind.Forbidden, sched.GetNoteKind(c + 1), "Forbidden beats must never be adjacent");
                }
                if (k == BeatNoteKind.HoldRelease)
                {
                    holdCount++;
                    Assert.AreEqual(BeatNoteKind.Normal, sched.GetNoteKind(c + 1), "Hold release must guarantee >=1 buffer beat");
                }
            }
            Assert.Greater(forbCount, 0);
            Assert.Greater(holdCount, 0);

            Assert.IsTrue(sched.ScheduleParryOnNextFreeBeat(5, out int pCycle));
            Assert.IsFalse(sched.ScheduleParryOnNextFreeBeat(pCycle, out _), "Only one active parry at a time");
        }

        [Test]
        public void Fever_SweetSpotHeat_LastStand_And_DecoupledUltimate()
        {
            var fever = new FeverTracker();
            for (int i = 0; i < 11; i++) Assert.IsFalse(fever.ApplyGrade(RhythmGrade.Great));
            Assert.IsTrue(fever.ApplyGrade(RhythmGrade.Great));
            Assert.IsTrue(fever.IsActive);
            fever.ApplyGrade(RhythmGrade.Good);
            Assert.IsFalse(fever.IsActive);

            var heat = new WeaponHeatSystem();
            heat.AddHeat(0.80f);
            Assert.IsTrue(heat.IsSweetSpot);
            Assert.AreEqual(1.35f, heat.DamageMultiplier, 0.001f);
            Assert.IsTrue(heat.AddHeat(0.25f)); // hits 100% -> triggers vent!
            Assert.IsFalse(heat.AddHeat(0.99f)); // still on cooldown

            var ls = new LastStandController();
            Assert.IsTrue(ls.CheckTrigger(1800f, 5000f));
            Assert.IsFalse(ls.CheckTrigger(1800f, 5000f)); // latched
            Assert.AreEqual(LastStandOutcome.None, ls.RegisterGoldenBeat(RhythmGrade.Great));
            Assert.AreEqual(LastStandOutcome.None, ls.RegisterGoldenBeat(RhythmGrade.Great));
            Assert.AreEqual(LastStandOutcome.Success, ls.RegisterGoldenBeat(RhythmGrade.Great));
            Assert.IsTrue(ls.CheckTrigger(700f, 5000f));
            Assert.AreEqual(2, ls.TriggerCount);
            Assert.IsFalse(ls.CheckTrigger(500f, 5000f)); // max 2/match

            var chain = new ChainSystem();
            chain.SetChainForTest(60);
            var ult = new UltimateEnergySystem();
            ult.SetEnergyForTest(100f);
            Assert.IsTrue(ult.TryCastNormal());
            Assert.AreEqual(60, chain.CurrentChain, "Normal Ultimate MUST NOT consume Chain");

            ult.SetEnergyForTest(100f);
            Assert.IsFalse(ult.TryCastTrue(chain, 0.25f), "Hold < 0.4s must not trigger True Ultimate");
            Assert.IsTrue(ult.TryCastTrue(chain, 0.45f));
            Assert.AreEqual(10, chain.CurrentChain, "True Ultimate sacrifices 50 chain");
        }

        [Test]
        public void TowerSynergy_And_BeatSync_And_NoDuplicates()
        {
            TowerKind l = TowerKind.Ice, r = TowerKind.Ice;
            TowerSynergyRules.ValidateLoadout(ref l, ref r);
            Assert.AreNotEqual(l, r);

            Assert.AreEqual(TowerSynergyKind.Superconduct, TowerSynergyRules.Resolve(TowerKind.Ice, TowerKind.Lightning).Kind);
            Assert.AreEqual(TowerSynergyKind.ShatterShrapnel, TowerSynergyRules.Resolve(TowerKind.Ice, TowerKind.Cannon).Kind);
            Assert.AreEqual(TowerSynergyKind.OverchargedRounds, TowerSynergyRules.Resolve(TowerKind.Lightning, TowerKind.Cannon).Kind);

            Assert.IsTrue(TowerSynergyRules.IsBeatEmpowered(0, 1, RhythmGrade.Great));
            Assert.IsFalse(TowerSynergyRules.IsBeatEmpowered(1, 1, RhythmGrade.Great));
            Assert.IsTrue(TowerSynergyRules.IsBeatEmpowered(1, 2, RhythmGrade.Great));
            Assert.IsFalse(TowerSynergyRules.IsBeatEmpowered(0, 1, RhythmGrade.Good));
        }

        [Test]
        public void UpgradeOffers_DotA_RerollCost_And_PactDownside()
        {
            Assert.AreEqual(50, UpgradeOfferRules.GetRerollCost(0));
            Assert.AreEqual(90, UpgradeOfferRules.GetRerollCost(1));
            Assert.AreEqual(130, UpgradeOfferRules.GetRerollCost(2));

            var cfg = GameConfigData.CreateDefault();
            var purchases = new Dictionary<UpgradeCardId, int>();
            var tags = new Dictionary<CardTag, int> { { CardTag.Rhythm, 2 } };
            var offers = UpgradeOfferRules.BuildDotAOffers(cfg, purchases, tags, 0, 1, TowerKind.Cannon, 0, TowerKind.Ice, 4800f, 5000f, 0, 42);
            Assert.AreEqual(3, offers.Count);
            Assert.AreEqual(TowerKind.Ice, offers[1].TowerKind, "Tower pillar must offer pre-selected Ice tower for slot 1");

            var pact = cfg.GetCard(UpgradeCardId.PactBloodFire);
            Assert.IsNotNull(pact);
            Assert.IsTrue(pact.isPact);
            Assert.AreEqual(0, pact.cost);
            Assert.IsFalse(string.IsNullOrWhiteSpace(pact.downsideText));
        }

        [Test]
        public void SaveService_AtomicBackup_Migration_And_ChecksumRecovery()
        {
            string tmpDir = Path.Combine(Path.GetTempPath(), "game2_dota_save_test");
            Directory.CreateDirectory(tmpDir);
            string path = Path.Combine(tmpDir, "save_v2.json");
            string bak = path + ".bak";
            string good = path + ".good.bak";
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(bak)) File.Delete(bak);
            if (File.Exists(good)) File.Delete(good);

            // Legacy v1 JSON migration test
            File.WriteAllText(path, "{\"version\":1,\"goldBlue\":2222,\"stage1Stars\":2,\"rhythmOffsetMs\":-33}");
            var migrated = SaveService.Load(path);
            Assert.AreEqual(2, migrated.schemaVersion);
            Assert.AreEqual(2222, migrated.goldBlue);
            Assert.AreEqual(-35, migrated.inputOffsetMs);
            Assert.AreEqual(1, migrated.stageProgress.Count);

            // Write valid v2 twice so .good.bak holds valid snapshot
            migrated.goldBlue = 3333;
            SaveService.Save(migrated, path);
            migrated.goldBlue = 4444;
            SaveService.Save(migrated, path);
            Assert.IsTrue(File.Exists(good));

            // Tamper checksum in primary file -> recovers from .good.bak
            string tampered = File.ReadAllText(path).Replace("4444", "9999");
            File.WriteAllText(path, tampered);
            var restored = SaveService.Load(path);
            Assert.AreEqual(3333, restored.goldBlue, "Tampered save should roll back to last known-good backup");

            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(bak)) File.Delete(bak);
            if (File.Exists(good)) File.Delete(good);
        }

        [Test]
        public void ConfigValidator_Passes_10Chapters_12Stages()
        {
            var cfg = GameConfigData.CreateDefault();
            var errors = ConfigValidator.Validate(cfg);
            Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
            Assert.AreEqual(10, cfg.chapters.Count);
            Assert.AreEqual(12, cfg.chapters[0].stages.Count);
        }

        [Test]
        public void ChallengeCode_Localization_And_OfflineAnalytics()
        {
            string code = ChallengeCodeService.Encode(1, 1, 20260417, 18450, 86);
            Assert.IsTrue(ChallengeCodeService.TryDecode(code, out var decoded));
            Assert.AreEqual(1, decoded.Chapter);
            Assert.AreEqual(1, decoded.Stage);
            Assert.AreEqual(20260417, decoded.Seed);
            Assert.AreEqual(18450, decoded.Score);
            Assert.AreEqual(86, decoded.GreatPct);

            // Tamper 1 digit -> rejected
            string bad = code.Replace("86", "99");
            Assert.IsFalse(ChallengeCodeService.TryDecode(bad, out _));

            LocalizationService.SetLanguage("en");
            Assert.AreEqual("SETTINGS", LocalizationService.T("set.title"));
            LocalizationService.SetLanguage("vi");
            Assert.AreEqual("CÀI ĐẶT", LocalizationService.T("set.title"));

            OfflineAnalyticsService.SuppressDiskWrite = true;
            OfflineAnalyticsService.ResetCounter();
            OfflineAnalyticsService.LogMatchEnd(true, "casual", 1, "victory", 150f, 6, 3000, 5000, 2200, 200, 120, 40, 15, 32, 2, 3, 1, 2, 1, 14.5f, "Default_90_210");
            OfflineAnalyticsService.LogOnboardingStep("first_great", true);
            OfflineAnalyticsService.LogShareCardExport("ch01_s01", 18450, 32);
            Assert.AreEqual(3, OfflineAnalyticsService.WrittenCount);
            OfflineAnalyticsService.SuppressDiskWrite = false;
        }

        [Test]
        public void Autoplay_ThreeProfiles_And_TightWindowOffsets_Work()
        {
            var casual = new AutoplayPolicy(20260417, "casual");
            var realistic = new AutoplayPolicy(20260417, "realistic");
            var perfect = new AutoplayPolicy(20260417, "perfect");

            int cG = 0, rG = 0, pG = 0;
            for (int i = 0; i < 400; i++)
            {
                if (casual.SampleNextGrade(false) == RhythmGrade.Great) cG++;
                if (realistic.SampleNextGrade(false) == RhythmGrade.Great) rG++;
                if (perfect.SampleNextGrade(false) == RhythmGrade.Great) pG++;
            }
            Assert.That(cG / 4f, Is.InRange(58f, 70f));
            Assert.That(rG / 4f, Is.InRange(80f, 88f));
            Assert.That(pG / 4f, Is.GreaterThanOrEqualTo(94f));

            double tightGreat = realistic.GetTapOffsetSeconds(RhythmGrade.Great, TimingPreset.Tight_75_180) * 1000.0;
            double tightGood = realistic.GetTapOffsetSeconds(RhythmGrade.Good, TimingPreset.Tight_75_180) * 1000.0;
            Assert.LessOrEqual(tightGreat, 75.0);
            Assert.That(tightGood, Is.InRange(76.0, 180.0));
        }

        [Test]
        public void MemoryOnlyProfile_StaysEnabled_AcrossGameManagerAwake()
        {
            SaveService.EnableMemoryOnlyTestProfile(new GameSaveData { goldBlue = 1234 });
            var go = new UnityEngine.GameObject("TmpGM_IsolationTest");
            try
            {
                go.AddComponent<Game2.Gameplay.Game2GameManager>();
                Assert.IsTrue(SaveService.IsMemoryOnlyTestProfile, "Game2GameManager.Awake must never clear memory-only save isolation set by test/capture bootstrap");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                SaveService.DisableMemoryOnlyTestProfile();
            }
        }
    }
}
