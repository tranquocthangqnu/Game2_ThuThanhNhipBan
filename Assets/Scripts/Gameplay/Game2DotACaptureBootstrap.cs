#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Game2.Core;
using Debug = UnityEngine.Debug;

namespace Game2.Gameplay
{
    /// <summary>
    /// Đợt A automated verification harness (activated ONLY when Logs/RUN_DOT_A.flag exists).
    /// Strictly isolates real save file in memory and routes offline analytics JSONL to Docs/Evidence/NangCapDotA/.
    /// Runs:
    ///   A) Editor/Game View warm-up & performance benchmarks (clearly labeled Editor)
    ///   B) 4 full-match deterministic autoplay sims (casual, realistic, perfect, realistic_tight_75_180)
    ///   C) All required high-res Đợt A screenshots + 9:16 Record Card
    ///   D) Continuous uncut 30 FPS real-match video covering all 6 waves + Boss + Victory
    /// </summary>
    public class Game2DotACaptureBootstrap : MonoBehaviour
    {
        private static string FlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A.flag");
        private static string VideoOnlyFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A_VIDEO_ONLY.flag");
        private const string FfmpegPath = @"C:\Windows\System32\ffmpeg.exe";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CheckBeforeLoad()
        {
            if (!File.Exists(FlagPath) && !File.Exists(VideoOnlyFlagPath)) return;
            SaveService.EnableMemoryOnlyTestProfile(new GameSaveData());
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "NangCapDotA");
            Directory.CreateDirectory(outDir);
            OfflineAnalyticsService.CustomOutputPath = Path.Combine(outDir, "analytics_offline.jsonl");
            OfflineAnalyticsService.SuppressDiskWrite = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckAndAttach()
        {
            if (!File.Exists(FlagPath) && !File.Exists(VideoOnlyFlagPath)) return;
            var go = new GameObject("Game2DotACaptureBootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<Game2DotACaptureBootstrap>();
        }

        private string _outDir;
        private Camera _cam;
        private RenderTexture _rt;
        private Texture2D _tex;
        private SafeAreaFitter[] _safeAreas;
        private Process _ffmpegProc;
        private Stream _ffmpegStdin;
        private int _encodedFrames;

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "NangCapDotA");
            Directory.CreateDirectory(_outDir);

            bool videoOnly = File.Exists(VideoOnlyFlagPath);
            if (!videoOnly)
            {
                string analyticsPath = Path.Combine(_outDir, "analytics_offline.jsonl");
                if (File.Exists(analyticsPath)) File.Delete(analyticsPath);
            }

            yield return null;
            yield return null;

            var gm = FindAnyObjectByType<Game2GameManager>();
            if (gm == null)
            {
                Debug.LogError("[DotA] Game2GameManager not found!");
                FinishAndExit(1);
                yield break;
            }
            _cam = gm.MainCamera != null ? gm.MainCamera : Camera.main;
            _safeAreas = FindObjectsByType<SafeAreaFitter>(FindObjectsSortMode.None);

            if (videoOnly)
            {
                string vPath = Path.Combine(_outDir, "Game2_DotA_RealMatch_30fps_9x16.mp4");
                yield return StartCoroutine(RecordRealMatchVideo(gm, vPath));
                gm.ShowLobbyDemoStand();
                yield return null;
                FinishAndExit(0);
                yield break;
            }

            // =========================================================================
            // STEP A — EDITOR PERFORMANCE BENCHMARKS (clearly tagged Editor/Game View)
            // =========================================================================
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            gm.SetDeterministicClockMode(false);
            var perfSb = new StringBuilder();
            perfSb.AppendLine("{");
            perfSb.AppendLine($"  \"environment\": \"Unity Editor {Application.unityVersion} (NOT real Android)\",");
            perfSb.AppendLine($"  \"warmupMs\": {Game2WarmupService.LastWarmupMs.ToString("0.00", ic)},");
            perfSb.AppendLine($"  \"playToLobbyMs\": {gm.StartupToLobbyMs.ToString("0.00", ic)},");

            float tClick = Time.realtimeSinceStartup;
            gm.StartNewBattle();
            float playToFirstEnemyMs = (Time.realtimeSinceStartup - tClick) * 1000f;
            perfSb.AppendLine($"  \"playToFirstEnemyMs\": {playToFirstEnemyMs.ToString("0.00", ic)},");

            // Wave 1 first 5s sample
            var w1Samples = new List<float>(350);
            float t = 0f, nextTap = 0.2f;
            while (t < 5.0f)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt; nextTap -= dt;
                if (dt > 0f && dt < 0.5f) w1Samples.Add(dt * 1000f);
                if (nextTap <= 0f) { gm.TriggerDeterministicTap(RhythmGrade.Great); nextTap = gm.Config.rhythmCycleSeconds; }
                yield return null;
            }
            var (w1Avg, w1P95, w1Max) = CalcStats(w1Samples);
            perfSb.AppendLine($"  \"wave1_5s\": {{\"fps\":{(1000f / w1Avg).ToString("0.0", ic)},\"avgMs\":{w1Avg.ToString("0.00", ic)},\"p95Ms\":{w1P95.ToString("0.00", ic)},\"maxMs\":{w1Max.ToString("0.00", ic)}}},");

            // Heavy horde + Boss + Ice/Lightning + True Ultimate
            gm.Battlefield.SetTower(0, TowerKind.Ice, 3);
            gm.Battlefield.SetTower(1, TowerKind.Lightning, 3);
            SpawnShowcaseHorde(gm, 26, includeBoss: true);
            gm.UltEnergy.SetEnergyForTest(100f);
            gm.Chain.SetChainForTest(55);
            var heavySamples = new List<float>(350);
            t = 0f; nextTap = 0.2f; bool castUlt = false;
            long gcBefore = GC.GetTotalMemory(false);
            while (t < 4.5f)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt; nextTap -= dt;
                if (dt > 0f && dt < 0.5f) heavySamples.Add(dt * 1000f);
                if (!castUlt && t >= 1.8f) { castUlt = true; gm.TryCastTrueUltimate(0.45f); }
                if (nextTap <= 0f) { gm.TriggerDeterministicTap(RhythmGrade.Great); nextTap = gm.Config.rhythmCycleSeconds; }
                yield return null;
            }
            long gcDeltaBytes = Math.Max(0, GC.GetTotalMemory(false) - gcBefore);
            var (hvAvg, hvP95, hvMax) = CalcStats(heavySamples);
            perfSb.AppendLine($"  \"heavy_horde_boss_ult\": {{\"fps\":{(1000f / hvAvg).ToString("0.0", ic)},\"avgMs\":{hvAvg.ToString("0.00", ic)},\"p95Ms\":{hvP95.ToString("0.00", ic)},\"maxMs\":{hvMax.ToString("0.00", ic)},\"gcDeltaKb\":{(gcDeltaBytes / 1024.0).ToString("0.0", ic)},\"maxEnemies\":{gm.Battlefield.MaxEnemyCountSeen},\"maxParticles\":{gm.Battlefield.MaxParticleCountSeen}}}");
            perfSb.AppendLine("}");
            File.WriteAllText(Path.Combine(_outDir, "editor_perf_summary.json"), perfSb.ToString());
            Debug.Log($"[DotA] PERF_EDITOR warmup={Game2WarmupService.LastWarmupMs.ToString("0.0", ic)}ms w1P95={w1P95.ToString("0.00", ic)}ms hvP95={hvP95.ToString("0.00", ic)}ms hvMax={hvMax.ToString("0.00", ic)}ms gc={(gcDeltaBytes / 1024.0).ToString("0.0", ic)}KB");

            // =========================================================================
            // STEP B — 4 FULL-MATCH AUTOPLAY SIMULATIONS (deterministic clock!)
            // =========================================================================
            var simSb = new StringBuilder();
            simSb.AppendLine("{");
            simSb.AppendLine("  \"runs\": [");
            var configs = new[]
            {
                ("casual", TimingPreset.Default_90_210, 20260417),
                ("realistic", TimingPreset.Default_90_210, 20260417),
                ("perfect", TimingPreset.Default_90_210, 20260417),
                ("realistic_tight", TimingPreset.Tight_75_180, 20260417)
            };
            for (int i = 0; i < configs.Length; i++)
            {
                var (prof, preset, seed) = configs[i];
                string realProf = prof.StartsWith("realistic") ? "realistic" : prof;
                string json = RunDeterministicBotMatch(gm, realProf, preset, seed, prof);
                simSb.Append("    " + json);
                simSb.AppendLine(i < configs.Length - 1 ? "," : "");
                Debug.Log($"[DotA] SIM_{prof}: {json}");
            }
            simSb.AppendLine("  ]");
            simSb.AppendLine("}");
            File.WriteAllText(Path.Combine(_outDir, "autoplay_summary.json"), simSb.ToString());

            // =========================================================================
            // STEP C — REQUIRED ĐỢT A SCREENSHOTS + 9:16 RECORD CARD
            // =========================================================================
            gm.SetDeterministicClockMode(true);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(3);
            CapturePng("01_Lobby_DotA_9x16.png", 1080, 1920);

            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(3);
            CapturePng("02_TowerSelect_Synergy_9x16.png", 1080, 1920);

            gm.SetScreen(GameScreenState.ChapterMap);
            yield return WaitFrames(3);
            CapturePng("03_ChapterMap_10x12_9x16.png", 1080, 1920);

            gm.OpenCalibration();
            gm.StartAutoCalibration();
            yield return WaitFrames(3);
            CapturePng("04_Calibration_8Beat_9x16.png", 1080, 1920);
            gm.CloseCalibration();

            // Battle Wave 1 + Onboarding bubble
            gm.Save.onboardingCompleted = false;
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.Ice, 2);
            gm.Battlefield.SetTower(1, TowerKind.Lightning, 2);
            gm.TickBattle(1.2f);
            gm.TriggerDeterministicTap(RhythmGrade.Great);
            yield return WaitFrames(2);
            CapturePng("05_Wave1_Synergy_IceLightning_9x16.png", 1080, 1920);
            gm.DismissOnboardingBubble();
            gm.DismissOnboardingBubble();

            // Forbidden Beat screenshot
            gm.BeatScheduler.ForceNote(gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime), BeatNoteKind.Forbidden);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CapturePng("06_ForbiddenBeat_RedX_9x16.png", 1080, 1920);

            // Hold-Release Beat screenshot
            gm.BeatScheduler.ForceNote(gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime), BeatNoteKind.HoldStart);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CapturePng("07_HoldRelease_Beat_9x16.png", 1080, 1920);

            // Fever + Sweet-Spot Heat screenshot
            gm.BeatScheduler.Reset();
            gm.Fever.TriggerMiniFever(5f);
            gm.WeaponHeat.Reset();
            gm.WeaponHeat.AddHeat(0.82f);
            SpawnShowcaseHorde(gm, 14, includeBoss: false);
            gm.TickBattle(0.05f);
            gm.TriggerDeterministicTap(RhythmGrade.Great);
            yield return WaitFrames(2);
            CapturePng("08_Fever_SweetSpotHeat_9x16.png", 1080, 1920);

            // Elite & Chieftain + New Enemy types (Webber/Jammer/RhythmArmor/Drummer/CountdownBomb)
            gm.Battlefield.ClearAllDynamicEntities();
            var w = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Webber), -2.0f, -0.5f);
            var j = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Jammer), -0.6f, -1.2f);
            if (j != null) { j.IsElite = true; j.Affix1 = EnemyAffix.BeatJam; }
            var c = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.RhythmArmor), 0.7f, -0.8f);
            if (c != null) { c.IsChieftain = true; c.BaseScale *= 1.3f; c.Affix1 = EnemyAffix.RhythmArmor; c.Affix2 = EnemyAffix.HasteAura; }
            var bm = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.CountdownBomb), 2.1f, -1.4f);
            if (bm != null) bm.BombBeatsLeft = 2;
            var dr = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Drummer), 0.0f, -2.5f);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CapturePng("09_NewEnemies_Elite_Chieftain_9x16.png", 1080, 1920);

            // Wave 4-5 pressure & wall cracks visual check
            gm.SetBattleStateForCapture(320, 0.38f, 0f);
            gm.Battlefield.SetWallVisual(0.38f);
            SpawnShowcaseHorde(gm, 18, includeBoss: false);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CapturePng("09b_Wave4_5_Pressure_WallCracks_9x16.png", 1080, 1920);

            // Upgrade screen with Tags, Pact downside & Reroll button
            gm.SetBattleStateForCapture(520, 0.85f, 8f);
            gm.SetScreen(GameScreenState.Upgrade);
            yield return WaitFrames(3);
            CapturePng("10_Upgrade_Tags_Reroll_9x16.png", 1080, 1920);

            // Boss Parry Beat + Normal Ult + True Ult
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5);
            EnemyUnit boss = null;
            for (int i = 0; i < 40 && boss == null; i++)
            {
                gm.TickBattle(0.05f);
                var p = gm.Battlefield.EnemyPool;
                for (int k = 0; k < p.Count; k++) if (p[k].Active && p[k].Def.kind == EnemyKind.Boss) { boss = p[k]; break; }
            }
            if (boss != null) { boss.X = 0f; boss.Y = -2.2f; gm.Battlefield.UpdateEnemyVisualTransform(boss); }
            gm.ForceBossTelegraphForCapture(0.68f);
            gm.BeatScheduler.ForceNote(gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime), BeatNoteKind.Parry);
            gm.UltEnergy.SetEnergyForTest(100f);
            gm.Chain.SetChainForTest(55);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CapturePng("11_Boss_ParryBeat_9x16.png", 1080, 1920);

            // True Ultimate blast frame
            gm.TryCastTrueUltimate(0.45f);
            gm.TickBattle(0.08f);
            yield return WaitFrames(2);
            CapturePng("12_Boss_TrueUltimate_9x16.png", 1080, 1920);

            // Victory + Challenge Code + 9:16 Record Card (with realistic match stats!)
            gm.Chain.Reset();
            for (int i = 0; i < 168; i++) gm.Chain.ApplyGrade(RhythmGrade.Great);
            for (int i = 0; i < 24; i++) gm.Chain.ApplyGrade(RhythmGrade.Good);
            for (int i = 0; i < 5; i++) gm.Chain.ApplyGrade(RhythmGrade.Miss);
            gm.SetBattleStateForCapture(320, 0.72f, 0f);
            gm.TriggerVictoryWithRewards();
            yield return WaitFrames(3);
            CapturePng("13_Victory_ChallengeCode_9x16.png", 1080, 1920);
            gm.ExportRecordCardPng(Path.Combine(_outDir, "14_RecordCard_9x16.png"));

            // Defeat
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(3);
            CapturePng("15_Defeat_9x16.png", 1080, 1920);

            // =========================================================================
            // STEP D — CONTINUOUS UNCUT 30 FPS REAL-MATCH VIDEO (6 WAVES + BOSS + WIN)
            // =========================================================================
            string videoPath = Path.Combine(_outDir, "Game2_DotA_RealMatch_30fps_9x16.mp4");
            yield return StartCoroutine(RecordRealMatchVideo(gm, videoPath));

            // Clean lobby handoff
            gm.ShowLobbyDemoStand();
            yield return null;
            FinishAndExit(0);
        }

        private string RunDeterministicBotMatch(Game2GameManager gm, string profile, TimingPreset preset, int seed, string label)
        {
            gm.SetDeterministicClockMode(true);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);
            gm.StartNewBattle();
            gm.Rhythm.SetTimingPreset(preset);
            var policy = new AutoplayPolicy(seed, profile);
            var waveDurs = new List<float>();

            const float dt = 0.05f;
            float maxSec = 260f;
            float t = 0f;
            float upgHold = 0f;
            float minHp = gm.WallMaxHp;
            int peakEnemies = 0;
            int nextCycle = 1;
            int rerolls = 0;
            int buys = 0;
            bool boughtThisBreak = false;
            float waveStart = 0f;
            int curWave = 0;
            int pressureWaves = 0;
            bool waveHadPressure = false;

            double scheduledTapTime = -1.0;
            bool hasScheduledTap = false;

            while (t < maxSec && gm.CurrentState != GameScreenState.Victory && gm.CurrentState != GameScreenState.Defeat)
            {
                t += dt;
                if (gm.CurrentState == GameScreenState.Battle)
                {
                    gm.TickBattle(dt);
                    if (gm.WallHp < minHp) minHp = gm.WallHp;
                    if (gm.Battlefield.ActiveEnemyCount > peakEnemies) peakEnemies = gm.Battlefield.ActiveEnemyCount;
                    if (gm.WaveWallHits > 0) waveHadPressure = true;

                    // Ultimate check
                    int engage = gm.CountEnemiesInEngageZone();
                    if (gm.UltEnergy.IsReady && (engage >= 4 || gm.BossActive))
                    {
                        if (policy.ShouldUseTrueUltimate(true, gm.Chain.CanUseUltimate, gm.BossActive, engage))
                            gm.TryCastTrueUltimate(0.45f);
                        else
                            gm.TryCastUltimate();
                    }

                    // Realistic unwarped beat scheduler driving REAL RhythmJudge!
                    double now = gm.BattleRealtime;
                    if (!hasScheduledTap)
                    {
                        double beatT = nextCycle * gm.Rhythm.CycleSeconds + (gm.Rhythm.TotalOffsetMs * 0.001);
                        var nk = gm.BeatScheduler.GetNoteKind(nextCycle);
                        if (nk == BeatNoteKind.Forbidden && policy.ShouldResistForbidden())
                        {
                            nextCycle++;
                            continue;
                        }
                        if (nk == BeatNoteKind.HoldStart && policy.ShouldSucceedHoldRelease())
                        {
                            scheduledTapTime = beatT + 0.02;
                            hasScheduledTap = true;
                        }
                        else
                        {
                            bool hi = gm.BossActive || (gm.CurrentTarget != null && gm.CurrentTarget.HasShield) || nk == BeatNoteKind.Parry || nk == BeatNoteKind.LastStandGold;
                            var sampled = (nk == BeatNoteKind.Parry && profile != "casual") ? RhythmGrade.Great : policy.SampleNextGrade(hi);
                            scheduledTapTime = beatT + policy.GetTapOffsetSeconds(sampled, preset);
                            hasScheduledTap = true;
                        }
                    }

                    if (hasScheduledTap && now >= scheduledTapTime)
                    {
                        var nk = gm.BeatScheduler.GetNoteKind(nextCycle);
                        if (nk == BeatNoteKind.HoldStart && policy.ShouldSucceedHoldRelease())
                        {
                            gm.FireHoldReleasePiercingShot();
                            nextCycle += 2;
                        }
                        else
                        {
                            if (!gm.Rhythm.IsOverheated(now)) gm.OnRhythmTap();
                            nextCycle = Math.Max(nextCycle + 1, gm.Rhythm.GetCurrentCycleIndex(now) + 1);
                        }
                        hasScheduledTap = false;
                    }
                }
                else if (gm.CurrentState == GameScreenState.Upgrade)
                {
                    if (upgHold <= 0.001f)
                    {
                        waveDurs.Add(Mathf.Max(0f, (float)gm.BattleRealtime - waveStart));
                        if (waveHadPressure) pressureWaves++;
                        waveHadPressure = false;
                        boughtThisBreak = false;
                        hasScheduledTap = false;
                    }
                    upgHold += dt;
                    if (!boughtThisBreak && upgHold >= 0.4f)
                    {
                        boughtThisBreak = true;
                        var offers = gm.GetBetweenWaveOffers();
                        if (AutoplayPolicy.ShouldReroll(offers, gm.BattleGold, gm.RerollsUsedThisMatch, gm.CurrentWaveIndex))
                        {
                            if (gm.TryRerollOffers()) { rerolls++; }
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            offers = gm.GetBetweenWaveOffers();
                            int idx = AutoplayPolicy.SelectBestUpgradeIndex(offers, gm.BattleGold, gm.WallHp / Mathf.Max(1f, gm.WallMaxHp));
                            if (idx >= 0 && gm.TryBuyBetweenWaveOffer(offers[idx])) buys++;
                            else break;
                        }
                    }
                    if (upgHold >= 0.8f)
                    {
                        upgHold = 0f;
                        waveStart = (float)gm.BattleRealtime;
                        curWave = gm.CurrentWaveIndex + 1;
                        gm.StartNextWaveEarly();
                        nextCycle = Math.Max(1, gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime) + 1);
                        hasScheduledTap = false;
                    }
                }
            }
            if (gm.CurrentState == GameScreenState.Victory || gm.CurrentState == GameScreenState.Defeat)
            {
                waveDurs.Add(Mathf.Max(0f, (float)gm.BattleRealtime - waveStart));
                if (waveHadPressure) pressureWaves++;
            }

            var ic = System.Globalization.CultureInfo.InvariantCulture;
            int total = Math.Max(1, gm.Chain.GreatCount + gm.Chain.GoodCount + gm.Chain.MissCount);
            float gPct = 100f * gm.Chain.GreatCount / total;
            string dursStr = "[" + string.Join(",", waveDurs.ConvertAll(d => d.ToString("0.0", ic))) + "]";
            return $"{{\"label\":\"{label}\",\"profile\":\"{profile}\",\"timing\":\"{preset}\",\"seed\":{seed},\"result\":\"{gm.CurrentState}\",\"durationSec\":{gm.BattleRealtime.ToString("0.0", ic)},\"waveReached\":{gm.CurrentWaveIndex + 1},\"waveDurs\":{dursStr},\"hpFinal\":{Mathf.CeilToInt(gm.WallHp)},\"hpMax\":{Mathf.CeilToInt(gm.WallMaxHp)},\"hpMin\":{Mathf.CeilToInt(minHp)},\"goldFinal\":{gm.BattleGold},\"buys\":{buys},\"rerolls\":{rerolls},\"great\":{gm.Chain.GreatCount},\"good\":{gm.Chain.GoodCount},\"miss\":{gm.Chain.MissCount},\"greatPct\":{gPct.ToString("0.0", ic)},\"bestChain\":{gm.Chain.BestChain},\"fever\":{gm.Fever.ActivationCount},\"normUlt\":{gm.NormalUltCasts},\"trueUlt\":{gm.TrueUltCasts},\"peakEnemies\":{peakEnemies},\"pressureWaves\":{pressureWaves},\"bossStuns\":{gm.BossStunCount},\"bossParries\":{gm.BossParryCount},\"forbRes\":{gm.ForbiddenResistedCount},\"holdOk\":{gm.HoldSuccessCount}}}";
        }

        private IEnumerator RecordRealMatchVideo(Game2GameManager gm, string outPath)
        {
            const int W = 720, H = 1280, FPS = 30;
            if (!StartFfmpegPipe(outPath, W, H, FPS))
            {
                Debug.LogError("[DotA] ffmpeg pipe failed!");
                yield break;
            }

            Time.captureFramerate = FPS;
            ApplySafeAreasForSize(W, H);
            gm.SetDeterministicClockMode(true);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);
            gm.StartNewBattle();
            var policy = new AutoplayPolicy(20260417, "realistic");

            float elapsed = 0f, upgHold = 0f, endHold = 0f;
            int nextCycle = 1;
            bool bought = false;
            bool hasTap = false;
            double tapTime = -1.0;
            const float Cap = 240f;

            while (elapsed < Cap)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                if (gm.CurrentState == GameScreenState.Battle)
                {
                    int engage = gm.CountEnemiesInEngageZone();
                    if (gm.UltEnergy.IsReady && (engage >= 4 || gm.BossActive))
                    {
                        if (policy.ShouldUseTrueUltimate(true, gm.Chain.CanUseUltimate, gm.BossActive, engage))
                            gm.TryCastTrueUltimate(0.45f);
                        else
                            gm.TryCastUltimate();
                    }

                    double now = gm.BattleRealtime;
                    if (!hasTap)
                    {
                        double beatT = nextCycle * gm.Rhythm.CycleSeconds + (gm.Rhythm.TotalOffsetMs * 0.001);
                        var nk = gm.BeatScheduler.GetNoteKind(nextCycle);
                        if (nk == BeatNoteKind.Forbidden && policy.ShouldResistForbidden())
                        {
                            nextCycle++;
                        }
                        else if (nk == BeatNoteKind.HoldStart && policy.ShouldSucceedHoldRelease())
                        {
                            tapTime = beatT + 0.02;
                            hasTap = true;
                        }
                        else
                        {
                            bool hi = gm.BossActive || nk == BeatNoteKind.Parry;
                            var g = (nk == BeatNoteKind.Parry) ? RhythmGrade.Great : policy.SampleNextGrade(hi);
                            tapTime = beatT + policy.GetTapOffsetSeconds(g, TimingPreset.Default_90_210);
                            hasTap = true;
                        }
                    }
                    if (hasTap && now >= tapTime)
                    {
                        var nk = gm.BeatScheduler.GetNoteKind(nextCycle);
                        if (nk == BeatNoteKind.HoldStart && policy.ShouldSucceedHoldRelease())
                        {
                            gm.FireHoldReleasePiercingShot();
                            nextCycle += 2;
                        }
                        else
                        {
                            if (!gm.Rhythm.IsOverheated(now)) gm.OnRhythmTap();
                            nextCycle = Math.Max(nextCycle + 1, gm.Rhythm.GetCurrentCycleIndex(now) + 1);
                        }
                        hasTap = false;
                    }
                }
                else if (gm.CurrentState == GameScreenState.Upgrade)
                {
                    upgHold += dt;
                    if (!bought && upgHold >= 0.8f)
                    {
                        bought = true;
                        for (int k = 0; k < 2; k++)
                        {
                            var offers = gm.GetBetweenWaveOffers();
                            int idx = AutoplayPolicy.SelectBestUpgradeIndex(offers, gm.BattleGold, gm.WallHp / Mathf.Max(1f, gm.WallMaxHp));
                            if (idx >= 0) gm.TryBuyBetweenWaveOffer(offers[idx]);
                            else break;
                        }
                    }
                    if (upgHold >= 1.6f)
                    {
                        upgHold = 0f;
                        bought = false;
                        hasTap = false;
                        gm.StartNextWaveEarly();
                        nextCycle = Math.Max(1, gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime) + 1);
                    }
                }
                else if (gm.CurrentState == GameScreenState.Victory || gm.CurrentState == GameScreenState.Defeat)
                {
                    endHold += dt;
                    if (endHold >= 2.5f) break;
                }

                yield return null;
                WriteVideoFrame(W, H);
            }

            SafeAreaFitter.ClearCaptureResolutionOverride();
            int frames = _encodedFrames;
            StopFfmpegPipe();
            Time.captureFramerate = 0;
            Debug.Log($"[DotA] VIDEO_DONE path={outPath} frames={frames} dur={frames / (float)FPS:0.0}s finalState={gm.CurrentState} wave={gm.CurrentWaveIndex + 1}");
        }

        private void SpawnShowcaseHorde(Game2GameManager gm, int count, bool includeBoss)
        {
            gm.Battlefield.ClearAllDynamicEntities();
            int spawned = 0;
            if (includeBoss)
            {
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Boss), 0f, -1.9f);
                spawned++;
            }
            EnemyKind[] kinds = { EnemyKind.Normal, EnemyKind.Fast, EnemyKind.Armor, EnemyKind.Shield, EnemyKind.Explosive, EnemyKind.RhythmArmor, EnemyKind.Webber };
            for (int i = 0; spawned < count; i++, spawned++)
            {
                float x = ((i % 5) - 2) * 1.35f;
                float y = -0.3f - (i / 5) * 0.95f;
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(kinds[i % kinds.Length]), x, Mathf.Clamp(y, -3.5f, 1.5f));
            }
        }

        private static (float avg, float p95, float max) CalcStats(List<float> s)
        {
            if (s == null || s.Count == 0) return (16.6f, 16.6f, 16.6f);
            s.Sort();
            float sum = 0f;
            for (int i = 0; i < s.Count; i++) sum += s[i];
            return (sum / s.Count, s[Mathf.Clamp(Mathf.FloorToInt(s.Count * 0.95f), 0, s.Count - 1)], s[s.Count - 1]);
        }

        private void CapturePng(string fileName, int w, int h)
        {
            PrepareRt(w, h);
            ApplySafeAreasForSize(w, h);
            float prevOrtho = _cam.orthographicSize;
            var prevT = _cam.targetTexture;
            var prevA = RenderTexture.active;

            _cam.targetTexture = _rt;
            Game2Battlefield.FitCameraToAspect(_cam, (float)w / h);
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply();

            _cam.targetTexture = prevT;
            _cam.orthographicSize = prevOrtho;
            RenderTexture.active = prevA;
            SafeAreaFitter.ClearCaptureResolutionOverride();
            Canvas.ForceUpdateCanvases();

            File.WriteAllBytes(Path.Combine(_outDir, fileName), _tex.EncodeToPNG());
        }

        private bool StartFfmpegPipe(string outPath, int w, int h, int fps)
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            _encodedFrames = 0;
            PrepareRt(w, h);
            var psi = new ProcessStartInfo
            {
                FileName = FfmpegPath,
                Arguments = $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {fps} -i - -vf vflip -c:v libx264 -preset superfast -crf 24 -pix_fmt yuv420p -movflags +faststart \"{outPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true
            };
            _ffmpegProc = Process.Start(psi);
            if (_ffmpegProc == null) return false;
            _ffmpegStdin = _ffmpegProc.StandardInput.BaseStream;
            return true;
        }

        private void WriteVideoFrame(int w, int h)
        {
            if (_ffmpegStdin == null || _ffmpegProc == null || _ffmpegProc.HasExited) return;
            PrepareRt(w, h);
            float prevOrtho = _cam.orthographicSize;
            var prevT = _cam.targetTexture;
            var prevA = RenderTexture.active;
            _cam.targetTexture = _rt;
            Game2Battlefield.FitCameraToAspect(_cam, (float)w / h);
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply(false);
            _cam.targetTexture = prevT;
            _cam.orthographicSize = prevOrtho;
            RenderTexture.active = prevA;
            byte[] raw = _tex.GetRawTextureData();
            _ffmpegStdin.Write(raw, 0, raw.Length);
            _encodedFrames++;
        }

        private void StopFfmpegPipe()
        {
            try
            {
                if (_ffmpegStdin != null) { _ffmpegStdin.Flush(); _ffmpegStdin.Close(); _ffmpegStdin = null; }
                if (_ffmpegProc != null) { _ffmpegProc.WaitForExit(30000); _ffmpegProc.Dispose(); _ffmpegProc = null; }
            }
            catch { }
        }

        private void ApplySafeAreasForSize(int w, int h)
        {
            SafeAreaFitter.SetCaptureResolutionOverride(w, h);
            if (_safeAreas != null)
                for (int i = 0; i < _safeAreas.Length; i++)
                    if (_safeAreas[i] != null) _safeAreas[i].Apply();
        }

        private void PrepareRt(int w, int h)
        {
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            if (_rt != null) _rt.Release();
            if (_tex != null) Destroy(_tex);
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            _tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        }

        private IEnumerator WaitFrames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private static int _pendingExitCode = -1;
        private static void OnPlayModeExit(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && _pendingExitCode >= 0)
            {
                int code = _pendingExitCode;
                _pendingExitCode = -1;
                EditorApplication.playModeStateChanged -= OnPlayModeExit;
                EditorApplication.Exit(code);
            }
        }

        private void FinishAndExit(int code)
        {
            Time.captureFramerate = 0;
            SafeAreaFitter.ClearCaptureResolutionOverride();
            StopFfmpegPipe();
            SaveService.DisableMemoryOnlyTestProfile();
            try { if (File.Exists(FlagPath)) File.Delete(FlagPath); } catch { }
            try { if (File.Exists(VideoOnlyFlagPath)) File.Delete(VideoOnlyFlagPath); } catch { }
            if (_rt != null) _rt.Release();
            _pendingExitCode = code;
            EditorApplication.playModeStateChanged -= OnPlayModeExit;
            EditorApplication.playModeStateChanged += OnPlayModeExit;
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
