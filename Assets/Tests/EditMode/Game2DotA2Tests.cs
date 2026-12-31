using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Game2.Core;

namespace Game2.Tests
{
    public class Game2DotA2Tests
    {
        [Test]
        public void Chain_TieredGain_And_AuxiliaryCap_PreventsInflation()
        {
            var chain = new ChainSystem();
            // Below 40: Great grants +2
            chain.ApplyGrade(RhythmGrade.Great);
            Assert.AreEqual(2, chain.CurrentChain);

            // At 40+: Great grants +1
            chain.SetChainForTest(40);
            chain.ApplyGrade(RhythmGrade.Great);
            Assert.AreEqual(41, chain.CurrentChain);

            // At 100+: Good maintains chain (+0) instead of inflating
            chain.SetChainForTest(100);
            chain.ApplyGrade(RhythmGrade.Good);
            Assert.AreEqual(100, chain.CurrentChain);

            // Auxiliary sources capped at MaxAuxiliaryChainPerMatch (10)
            chain.Reset();
            Assert.AreEqual(4, chain.ApplyAuxiliaryChainBonus(4));
            Assert.AreEqual(6, chain.ApplyAuxiliaryChainBonus(8));
            Assert.AreEqual(0, chain.ApplyAuxiliaryChainBonus(5));
            Assert.AreEqual(ChainSystem.MaxAuxiliaryChainPerMatch, chain.AuxiliaryChainEarned);
            Assert.AreEqual(10, chain.CurrentChain);

            // Simulate realistic (~84% Great, 13% Good, 3% Miss) and perfect (~96% Great) 160-tap matches
            var rBot = new AutoplayPolicy(20260417, "realistic");
            chain.Reset();
            for (int i = 0; i < 160; i++)
                chain.ApplyGrade(rBot.SampleNextGrade(false));
            Assert.That(chain.BestChain, Is.InRange(80, 140), $"Realistic 160-tap bestChain={chain.BestChain}");

            var pBot = new AutoplayPolicy(20260417, "perfect");
            chain.Reset();
            for (int i = 0; i < 160; i++)
                chain.ApplyGrade(pBot.SampleNextGrade(false));
            Assert.That(chain.BestChain, Is.InRange(110, 180), $"Perfect 160-tap bestChain={chain.BestChain}");
        }

        [Test]
        public void Economy_WaveGoldWeights_KeepWave1Affordable_Wave2CasualSafe_AndWave6Bounded()
        {
            var cfg = GameConfigData.CreateDefault();
            int[] waveWeightedGold = new int[6];
            for (int w = 0; w < 6; w++)
            {
                var wave = cfg.waves[w];
                float sum = 0f;
                for (int i = 0; i < wave.entries.Count; i++)
                {
                    var ent = wave.entries[i];
                    var def = cfg.GetEnemy(ent.kind);
                    float eliteMult = ent.isChieftain ? 2.2f : (ent.isElite ? 1.4f : 1.0f);
                    sum += Mathf.Max(1, Mathf.RoundToInt(def.goldReward * wave.goldWeight * eliteMult)) * ent.count;
                }
                waveWeightedGold[w] = Mathf.RoundToInt(sum) + wave.waveClearBonus;
            }

            // Wave 1 gold buys at least 1 card, never all 3
            int goldAfterW1 = cfg.startBattleGold + waveWeightedGold[0];
            var offers = UpgradeOfferRules.BuildDotAOffers(cfg, new Dictionary<UpgradeCardId, int>(), new Dictionary<CardTag, int>(), 0, 1, TowerKind.Ice, 0, TowerKind.Lightning, cfg.baseWallMaxHp, cfg.baseWallMaxHp, 0, 100);
            int affordable = 0, totalCost = 0;
            for (int i = 0; i < offers.Count; i++)
            {
                if (goldAfterW1 >= offers[i].Cost) affordable++;
                totalCost += offers[i].Cost;
            }
            Assert.GreaterOrEqual(affordable, 1, $"Wave 1 gold {goldAfterW1} must afford >=1 card");
            Assert.Less(goldAfterW1, totalCost, $"Wave 1 gold {goldAfterW1} must not buy all 3 cards ({totalCost})");

            // Wave 1+2 easily buys cheapest shop card
            int minCost = int.MaxValue;
            foreach (var c in cfg.upgradeCards)
                if (c.cost > 0 && c.cost < minCost) minCost = c.cost;
            Assert.GreaterOrEqual(goldAfterW1 + waveWeightedGold[1], minCost);

            // Wave 6 bounded so gold surplus doesn't balloon at Boss
            Assert.Less(waveWeightedGold[5], 300, $"Wave 6 weighted gold {waveWeightedGold[5]} should stay <300");
        }

        [Test]
        public void FloatingLabelRules_CapsAtTwo_PrioritizesThreats_AndExcludesJudgmentZone()
        {
            var candidates = new List<EnemyLabelCandidate>
            {
                new EnemyLabelCandidate(0, -2.5f, 0.5f, EnemyKind.Drummer, false, false, 0, false),
                new EnemyLabelCandidate(1, -2.2f, 0.8f, EnemyKind.RhythmArmor, false, false, 0, false),
                new EnemyLabelCandidate(2, -1.8f, 1.0f, EnemyKind.Webber, false, false, 0, true),      // prio 90
                new EnemyLabelCandidate(3, 0.0f, 1.2f, EnemyKind.CountdownBomb, false, false, 1, false), // prio 120 BUT inside judgment exclusion!
                new EnemyLabelCandidate(4, 2.4f, 0.6f, EnemyKind.RhythmArmor, true, true, 0, false),   // prio 80 (Chieftain)
                new EnemyLabelCandidate(5, 2.0f, -4.2f, EnemyKind.CountdownBomb, false, false, 1, false) // below minVisibleY
            };

            var selected = new List<int>();
            FloatingLabelRules.SelectVisibleLabels(candidates, 0.0f, 1.0f, true, selected);

            Assert.AreEqual(2, selected.Count, "Must display strictly at most 2 enemy status labels");
            Assert.AreEqual(2, candidates[selected[0]].Index, "Highest-priority valid label (Webber) must be selected first");
            Assert.AreEqual(4, candidates[selected[1]].Index, "Second label must be Chieftain (distant & unobstructed)");

            // Verify pairwise spacing & compact label text
            var a = candidates[selected[0]];
            var b = candidates[selected[1]];
            float dist = Mathf.Sqrt((a.X - b.X) * (a.X - b.X) + (a.LabelY - b.LabelY) * (a.LabelY - b.LabelY));
            Assert.GreaterOrEqual(dist, FloatingLabelRules.MinPairwiseLabelDistance);
            Assert.AreEqual("TƠ", FloatingLabelRules.GetCompactLabel(a, out _));
            Assert.AreEqual("THỦ LĨNH", FloatingLabelRules.GetCompactLabel(b, out _));
        }

        [Test]
        public void TowerVisualTheme_DistinctIceCyan_Vs_LightningPurpleGold()
        {
            var ice = TowerSynergyRules.GetVisualTheme(TowerKind.Ice);
            var light = TowerSynergyRules.GetVisualTheme(TowerKind.Lightning);

            Assert.AreEqual("❄", ice.Symbol);
            Assert.AreEqual("⚡", light.Symbol);
            Assert.AreEqual("BĂNG", ice.BadgeLabel);
            Assert.AreEqual("SÉT", light.BadgeLabel);
            Assert.Greater(ice.PrimaryG, light.PrimaryG + 0.3f, "Ice must be distinctly brighter cyan/green than purple Lightning");
            Assert.Greater(light.PrimaryR, ice.PrimaryR + 0.3f, "Lightning must be distinctly stronger purple/red than cyan Ice");
        }

        [Test]
        public void BossParry_And_IceFreezeImmunity_ConfigRules()
        {
            var cfg = GameConfigData.CreateDefault();
            var boss = cfg.GetEnemy(EnemyKind.Boss);
            Assert.Less(boss.towerDamageMultiplier, 1f, "Boss must resist tower spam so Parry/Weakpoint phase shines");
            Assert.LessOrEqual(boss.maxHp, 9600f * 1.25f, "Boss HP must not inflate >25% over Dot A baseline");
            Assert.AreEqual(3, boss.weakpointHitsToStun);

            var sched = new RhythmBeatScheduler();
            sched.Reset();
            Assert.IsTrue(sched.ScheduleParryOnNextFreeBeat(8, out int assigned));
            Assert.AreEqual(8, assigned);
            Assert.AreEqual(BeatNoteKind.Parry, sched.GetNoteKind(assigned));
            Assert.IsFalse(sched.ScheduleParryOnNextFreeBeat(assigned, out _));

            var errors = ConfigValidator.Validate(cfg);
            Assert.AreEqual(0, errors.Count, string.Join("; ", errors));
        }

        [Test]
        public void TowerSprites_IceAndLightning_ExistAndVisuallyDiffer()
        {
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Art", "Sprites", "Characters");
            string icePath = Path.Combine(dir, "tower_ice.png");
            string lightPath = Path.Combine(dir, "tower_lightning.png");
            Assert.IsTrue(File.Exists(icePath), "tower_ice.png missing");
            Assert.IsTrue(File.Exists(lightPath), "tower_lightning.png missing");

            var iceTex = new Texture2D(2, 2);
            var lightTex = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(iceTex.LoadImage(File.ReadAllBytes(icePath)));
                Assert.IsTrue(lightTex.LoadImage(File.ReadAllBytes(lightPath)));

                var icePx = iceTex.GetPixels();
                var lightPx = lightTex.GetPixels();
                float iceRG = 0f, lightRG = 0f;
                int iceCnt = 0, lightCnt = 0;
                for (int i = 0; i < icePx.Length; i++)
                {
                    if (icePx[i].a > 0.5f && icePx[i].b > icePx[i].r + 0.1f) { iceRG += icePx[i].g - icePx[i].r; iceCnt++; }
                }
                for (int i = 0; i < lightPx.Length; i++)
                {
                    if (lightPx[i].a > 0.5f && lightPx[i].r > 0.45f && lightPx[i].b > 0.45f) { lightRG += lightPx[i].r - lightPx[i].g; lightCnt++; }
                }
                Assert.Greater(iceCnt, 1000, "Ice sprite should contain abundant cyan crystal pixels");
                Assert.Greater(lightCnt, 1000, "Lightning sprite should contain abundant purple-gold energy pixels");
                Assert.Greater(lightRG / lightCnt, 0.15f, "Lightning purple pixels must clearly separate red vs green");
                Assert.Greater(iceRG / iceCnt, 0.15f, "Ice cyan pixels must clearly separate green vs red");
            }
            finally
            {
                Object.DestroyImmediate(iceTex);
                Object.DestroyImmediate(lightTex);
            }
        }
    }
}
