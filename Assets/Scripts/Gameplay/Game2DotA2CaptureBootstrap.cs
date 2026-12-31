#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Game2.Core;
using Debug = UnityEngine.Debug;

namespace Game2.Gameplay
{
    /// <summary>
    /// Đợt A2 verification harness (activated ONLY when Logs/RUN_DOT_A2.flag or Logs/RUN_DOT_A2_SIM_ONLY.flag exists).
    /// Strictly isolates real save file in memory.
    /// Produces:
    ///   - editor_perf_summary_a2.json (clean post-warmup Unity Editor/Game View perf)
    ///   - autoplay_summary_a2.json (5 runs: casual, realistic, perfect, realistic_tight, realistic_seed2)
    ///   - Unstaged continuous screenshots taken straight from the live realistic match + 30fps uncut video
    ///   - screenshots_manifest.json with exact wave/time/HP/gold/chain/activeEnemyLabels matching the match log
    /// </summary>
    public class Game2DotA2CaptureBootstrap : MonoBehaviour
    {
        private static string FullFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A2.flag");
        private static string SimOnlyFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A2_SIM_ONLY.flag");
        private const string FfmpegPath = @"C:\Windows\System32\ffmpeg.exe";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CheckBeforeLoad()
        {
            if (!File.Exists(FullFlagPath) && !File.Exists(SimOnlyFlagPath)) return;
            SaveService.EnableMemoryOnlyTestProfile(new GameSaveData());
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "NangCapDotA2");
            Directory.CreateDirectory(outDir);
            OfflineAnalyticsService.CustomOutputPath = Path.Combine(outDir, "analytics_offline_a2.jsonl");
            OfflineAnalyticsService.SuppressDiskWrite = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckAndAttach()
        {
            if (!File.Exists(FullFlagPath) && !File.Exists(SimOnlyFlagPath)) return;
            var go = new GameObject("Game2DotA2CaptureBootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<Game2DotA2CaptureBootstrap>();
        }

        private string _outDir;
        private Camera _cam;
        private RenderTexture _rt;
        private Texture2D _tex;
        private SafeAreaFitter[] _safeAreas;
        private Process _ffmpegProc;
        private Stream _ffmpegStdin;
        private int _encodedFrames;
        private readonly List<string> _manifestEntries = new List<string>();

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "NangCapDotA2");
            Directory.CreateDirectory(_outDir);

            bool simOnly = File.Exists(SimOnlyFlagPath) && !File.Exists(FullFlagPath);
            string analyticsPath = Path.Combine(_outDir, "analytics_offline_a2.jsonl");
            if (File.Exists(analyticsPath)) File.Delete(analyticsPath);

            yield return null;
            yield return null;

            var gm = FindAnyObjectByType<Game2GameManager>();
            if (gm == null)
            {
                Debug.LogError("[DotA2] Game2GameManager not found!");
                FinishAndExit(1);
                yield break;
            }
            _cam = gm.MainCamera != null ? gm.MainCamera : Camera.main;
            _safeAreas = FindObjectsByType<SafeAreaFitter>(FindObjectsSortMode.None);

            // =========================================================================
            // PART A — EDITOR PERFORMANCE BENCHMARKS (post-warmup, clean steady-state)
            // =========================================================================
            var ic = CultureInfo.InvariantCulture;
            gm.SetDeterministicClockMode(false);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);

            float tClick = Time.realtimeSinceStartup;
            gm.StartNewBattle();
            float playToFirstEnemyMs = (Time.realtimeSinceStartup - tClick) * 1000f;
            // Let 3 settle frames absorb scene transition / canvas activation
            yield return WaitFrames(3);

            var w1Samples = new List<float>(350);
            float t = 0f, nextTap = 0.25f;
            while (t < 5.0f)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt; nextTap -= dt;
                if (dt > 0f && dt < 0.5f) w1Samples.Add(dt * 1000f);
                if (nextTap <= 0f) { gm.TriggerDeterministicTap(RhythmGrade.Great); nextTap = gm.Config.rhythmCycleSeconds; }
                yield return null;
            }
            var (w1Avg, w1P95, w1Max) = CalcStats(w1Samples);

            // Heavy horde + Boss + Ice/Lightning + True Ultimate (settle 3 frames after spawning)
            gm.Battlefield.SetTower(0, TowerKind.Ice, 3);
            gm.Battlefield.SetTower(1, TowerKind.Lightning, 3);
            SpawnHordeForPerf(gm, 26, includeBoss: true);
            gm.UltEnergy.SetEnergyForTest(100f);
            gm.Chain.SetChainForTest(55);
            yield return WaitFrames(3);
            GC.Collect();
            long gcBefore = GC.GetTotalMemory(false);

            var heavySamples = new List<float>(350);
            t = 0f; nextTap = 0.25f; bool castUlt = false;
            int hvFrame = 0, hvMaxFrame = 0;
            float hvMaxSeen = 0f, hvMaxTime = 0f;
            while (t < 4.5f)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt; nextTap -= dt; hvFrame++;
                if (dt > 0f && dt < 0.5f)
                {
                    float ms = dt * 1000f;
                    heavySamples.Add(ms);
                    if (ms > hvMaxSeen) { hvMaxSeen = ms; hvMaxFrame = hvFrame; hvMaxTime = t; }
                }
                if (!castUlt && t >= 1.8f) { castUlt = true; gm.TryCastTrueUltimate(0.45f); }
                if (nextTap <= 0f) { gm.TriggerDeterministicTap(RhythmGrade.Great); nextTap = gm.Config.rhythmCycleSeconds; }
                yield return null;
            }
            long gcDeltaBytes = Math.Max(0, GC.GetTotalMemory(false) - gcBefore);
            var (hvAvg, hvP95, hvMax) = CalcStats(heavySamples);

            var perfSb = new StringBuilder();
            perfSb.AppendLine("{");
            perfSb.AppendLine($"  \"environment\": \"Unity Editor {Application.unityVersion} (NOT real Android)\",");
            perfSb.AppendLine($"  \"warmupMs\": {Game2WarmupService.LastWarmupMs.ToString("0.00", ic)},");
            perfSb.AppendLine($"  \"playToLobbyMs\": {gm.StartupToLobbyMs.ToString("0.00", ic)},");
            perfSb.AppendLine($"  \"playToFirstEnemyMs\": {playToFirstEnemyMs.ToString("0.00", ic)},");
            perfSb.AppendLine($"  \"wave1_5s\": {{\"fps\":{(1000f / w1Avg).ToString("0.0", ic)},\"avgMs\":{w1Avg.ToString("0.00", ic)},\"p95Ms\":{w1P95.ToString("0.00", ic)},\"maxMs\":{w1Max.ToString("0.00", ic)}}},");
            perfSb.AppendLine($"  \"heavy_horde_boss_ult\": {{\"fps\":{(1000f / hvAvg).ToString("0.0", ic)},\"avgMs\":{hvAvg.ToString("0.00", ic)},\"p95Ms\":{hvP95.ToString("0.00", ic)},\"maxMs\":{hvMax.ToString("0.00", ic)},\"maxFrame\":{hvMaxFrame},\"maxTimeSec\":{hvMaxTime.ToString("0.00", ic)},\"gcDeltaKb\":{(gcDeltaBytes / 1024.0).ToString("0.0", ic)},\"maxEnemies\":{gm.Battlefield.MaxEnemyCountSeen},\"maxBullets\":{gm.Battlefield.MaxBulletCountSeen},\"maxParticles\":{gm.Battlefield.MaxParticleCountSeen}}}");
            perfSb.AppendLine("}");
            File.WriteAllText(Path.Combine(_outDir, "editor_perf_summary_a2.json"), perfSb.ToString());
            Debug.Log($"[DotA2] PERF warmup={Game2WarmupService.LastWarmupMs.ToString("0.0", ic)}ms w1P95={w1P95.ToString("0.00", ic)}ms w1Max={w1Max.ToString("0.00", ic)}ms hvP95={hvP95.ToString("0.00", ic)}ms hvMax={hvMax.ToString("0.00", ic)}ms(f={hvMaxFrame},t={hvMaxTime.ToString("0.00", ic)}s) gc={(gcDeltaBytes / 1024.0).ToString("0.0", ic)}KB maxE={gm.Battlefield.MaxEnemyCountSeen} maxB={gm.Battlefield.MaxBulletCountSeen} maxP={gm.Battlefield.MaxParticleCountSeen}");

            // =========================================================================
            // PART B — 5 FULL-MATCH AUTOPLAY SIMULATIONS
            // =========================================================================
            var simSb = new StringBuilder();
            simSb.AppendLine("{");
            simSb.AppendLine("  \"runs\": [");
            var runs = new[]
            {
                ("casual", "casual", TimingPreset.Default_90_210, 20260417),
                ("realistic", "realistic", TimingPreset.Default_90_210, 20260417),
                ("perfect", "perfect", TimingPreset.Default_90_210, 20260417),
                ("realistic_tight", "realistic", TimingPreset.Tight_75_180, 20260417),
                ("realistic_seed2", "realistic", TimingPreset.Default_90_210, 20260509)
            };
            for (int i = 0; i < runs.Length; i++)
            {
                var (label, prof, preset, seed) = runs[i];
                string json = RunDeterministicBotMatch(gm, prof, preset, seed, label);
                simSb.Append("    " + json);
                simSb.AppendLine(i < runs.Length - 1 ? "," : "");
                Debug.Log($"[DotA2] SIM_{label}: {json}");
            }
            simSb.AppendLine("  ]");
            simSb.AppendLine("}");
            File.WriteAllText(Path.Combine(_outDir, "autoplay_summary_a2.json"), simSb.ToString());

            if (simOnly)
            {
                gm.ShowLobbyDemoStand();
                yield return null;
                FinishAndExit(0);
                yield break;
            }

            // =========================================================================
            // PART C — LOBBY / TOWER SCREENS + UNSTAGED LIVE MATCH VIDEO & SHOTS
            // =========================================================================
            gm.SetDeterministicClockMode(true);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(3);
            CapturePng("01_Lobby_DotA2_9x16.png", 1080, 1920);
            AddManifest("01_Lobby_DotA2_9x16.png", "Lobby", gm);

            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(3);
            CapturePng("02_TowerSelect_IceVsLightning_9x16.png", 1080, 1920);
            AddManifest("02_TowerSelect_IceVsLightning_9x16.png", "TowerWall (Ice vs Lightning)", gm);

            string videoPath = Path.Combine(_outDir, "Game2_DotA2_RealMatch_30fps_9x16.mp4");
            yield return StartCoroutine(RecordLiveMatchAndUnstagedShots(gm, videoPath));

            var manSb = new StringBuilder();
            manSb.AppendLine("[");
            for (int i = 0; i < _manifestEntries.Count; i++)
                manSb.AppendLine("  " + _manifestEntries[i] + (i < _manifestEntries.Count - 1 ? "," : ""));
            manSb.AppendLine("]");
            File.WriteAllText(Path.Combine(_outDir, "screenshots_manifest.json"), manSb.ToString());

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
            var waveEarned = new List<int>();
            var waveSpent = new List<int>();
            var waveGoldEnd = new List<int>();

            const float dt = 0.02f;
            float maxSec = 260f;
            float t = 0f;
            float upgHold = 0f;
            float minHp = gm.WallMaxHp;
            int peakEnemies = 0, peakBullets = 0, peakParticles = 0;
            int nextCycle = 1;
            int rerolls = 0;
            int buys = 0;
            int buysAfterW1 = 0;
            bool boughtThisBreak = false;
            float waveStart = 0f;
            int pressureWaves = 0;
            int wallDamageWaves = 0;
            bool waveHadContact = false;
            bool waveHadWallDmg = false;

            double scheduledTapTime = -1.0;
            bool hasScheduledTap = false;

            while (t < maxSec && gm.CurrentState != GameScreenState.Victory && gm.CurrentState != GameScreenState.Defeat)
            {
                t += dt;
                if (gm.CurrentState == GameScreenState.Battle)
                {
                    // Ultimate check
                    int engage = gm.CountEnemiesInEngageZone();
                    if (gm.UltEnergy.IsReady && (engage >= 5 || gm.BossActive))
                    {
                        if (policy.ShouldUseTrueUltimate(true, gm.Chain.CanUseUltimate, gm.BossActive, engage, gm.Chain.CurrentChain))
                            gm.TryCastTrueUltimate(0.45f);
                        else
                            gm.TryCastUltimate();
                    }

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
                            nextCycle += gm.BeatScheduler.GetNoteKind(nextCycle + 1) == BeatNoteKind.Parry ? 1 : 2;
                        }
                        else
                        {
                            if (!gm.Rhythm.IsOverheated(now)) gm.OnRhythmTap();
                            nextCycle = Math.Max(nextCycle + 1, gm.Rhythm.GetCurrentCycleIndex(now) + 1);
                        }
                        hasScheduledTap = false;
                    }

                    gm.TickBattle(dt);

                    if (gm.WallHp < minHp) minHp = gm.WallHp;
                    if (gm.Battlefield.ActiveEnemyCount > peakEnemies) peakEnemies = gm.Battlefield.ActiveEnemyCount;
                    if (gm.Battlefield.ActiveBulletCount > peakBullets) peakBullets = gm.Battlefield.ActiveBulletCount;
                    if (gm.Battlefield.ActiveParticleCount > peakParticles) peakParticles = gm.Battlefield.ActiveParticleCount;
                    if (gm.WaveHadWallContact || gm.WaveWallHits > 0) waveHadContact = true;
                    if (gm.WaveWallHits > 0) waveHadWallDmg = true;
                }
                else if (gm.CurrentState == GameScreenState.Upgrade)
                {
                    if (upgHold <= 0.001f)
                    {
                        waveDurs.Add(Mathf.Max(0f, (float)gm.BattleRealtime - waveStart));
                        if (waveHadContact) pressureWaves++;
                        if (waveHadWallDmg) wallDamageWaves++;
                        waveHadContact = false;
                        waveHadWallDmg = false;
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
                            if (idx >= 0 && gm.TryBuyBetweenWaveOffer(offers[idx]))
                            {
                                buys++;
                                if (gm.CurrentWaveIndex == 0) buysAfterW1++;
                            }
                            else break;
                        }
                        waveEarned.Add(gm.WaveGoldEarned);
                        waveSpent.Add(gm.WaveGoldSpent);
                        waveGoldEnd.Add(gm.BattleGold);
                    }
                    if (upgHold >= 0.8f)
                    {
                        upgHold = 0f;
                        waveStart = (float)gm.BattleRealtime;
                        gm.StartNextWaveEarly();
                        nextCycle = Math.Max(1, gm.Rhythm.GetCurrentCycleIndex(gm.BattleRealtime) + 1);
                        hasScheduledTap = false;
                    }
                }
            }

            if (gm.CurrentState == GameScreenState.Victory || gm.CurrentState == GameScreenState.Defeat)
            {
                waveDurs.Add(Mathf.Max(0f, (float)gm.BattleRealtime - waveStart));
                waveEarned.Add(gm.WaveGoldEarned);
                waveSpent.Add(gm.WaveGoldSpent);
                waveGoldEnd.Add(gm.BattleGold);
                if (waveHadContact) pressureWaves++;
                if (waveHadWallDmg) wallDamageWaves++;
            }

            var ic = CultureInfo.InvariantCulture;
            int total = Math.Max(1, gm.Chain.GreatCount + gm.Chain.GoodCount + gm.Chain.MissCount);
            float gPct = 100f * gm.Chain.GreatCount / total;
            string dursStr = "[" + string.Join(",", waveDurs.ConvertAll(d => d.ToString("0.0", ic))) + "]";
            string earnedStr = "[" + string.Join(",", waveEarned) + "]";
            string spentStr = "[" + string.Join(",", waveSpent) + "]";
            string endStr = "[" + string.Join(",", waveGoldEnd) + "]";
            return $"{{\"label\":\"{label}\",\"profile\":\"{profile}\",\"timing\":\"{preset}\",\"seed\":{seed},\"result\":\"{gm.CurrentState}\",\"durationSec\":{gm.BattleRealtime.ToString("0.0", ic)},\"waveReached\":{gm.CurrentWaveIndex + 1},\"waveDurs\":{dursStr},\"waveGoldEarned\":{earnedStr},\"waveGoldSpent\":{spentStr},\"waveGoldEnd\":{endStr},\"hpFinal\":{Mathf.CeilToInt(gm.WallHp)},\"hpMax\":{Mathf.CeilToInt(gm.WallMaxHp)},\"hpMin\":{Mathf.CeilToInt(minHp)},\"goldFinal\":{gm.BattleGold},\"buys\":{buys},\"buysAfterW1\":{buysAfterW1},\"rerolls\":{rerolls},\"great\":{gm.Chain.GreatCount},\"good\":{gm.Chain.GoodCount},\"miss\":{gm.Chain.MissCount},\"greatPct\":{gPct.ToString("0.0", ic)},\"bestChain\":{gm.Chain.BestChain},\"auxChain\":{gm.Chain.AuxiliaryChainEarned},\"fever\":{gm.Fever.ActivationCount},\"normUlt\":{gm.NormalUltCasts},\"trueUlt\":{gm.TrueUltCasts},\"peakEnemies\":{peakEnemies},\"peakBullets\":{peakBullets},\"peakParticles\":{peakParticles},\"pressureWaves\":{pressureWaves},\"wallDamageWaves\":{wallDamageWaves},\"bossTelegraphs\":{gm.BossTelegraphCount},\"bossStuns\":{gm.BossStunCount},\"bossParries\":{gm.BossParryCount},\"forbRes\":{gm.ForbiddenResistedCount},\"holdOk\":{gm.HoldSuccessCount}}}";
        }

        private IEnumerator RecordLiveMatchAndUnstagedShots(Game2GameManager gm, string outPath)
        {
            const int W = 720, H = 1280, FPS = 30;
            if (!StartFfmpegPipe(outPath, W, H, FPS))
            {
                Debug.LogError("[DotA2] ffmpeg pipe failed!");
                yield break;
            }

            Time.captureFramerate = FPS;
            ApplySafeAreasForSize(W, H);
            gm.SetDeterministicClockMode(true);
            gm.SelectTowerPair(TowerKind.Ice, TowerKind.Lightning);
            gm.StartNewBattle();
            var policy = new AutoplayPolicy(20260417, "realistic");

            bool shotW1 = false, shotW2 = false, shotW3 = false, shotW4 = false, shotW5 = false;
            bool shotUpg = false, shotBossParry = false, shotBossStunUlt = false, shotWin = false;
            int prevBossParry = 0, prevBossStun = 0;

            float elapsed = 0f, upgHold = 0f, endHold = 0f;
            int nextCycle = 1;
            bool bought = false, hasTap = false;
            double tapTime = -1.0;
            const float Cap = 220f;

            while (elapsed < Cap)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                if (gm.CurrentState == GameScreenState.Battle)
                {
                    int engage = gm.CountEnemiesInEngageZone();
                    if (gm.UltEnergy.IsReady && (engage >= 5 || gm.BossActive))
                    {
                        if (policy.ShouldUseTrueUltimate(true, gm.Chain.CanUseUltimate, gm.BossActive, engage, gm.Chain.CurrentChain))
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
                            nextCycle += gm.BeatScheduler.GetNoteKind(nextCycle + 1) == BeatNoteKind.Parry ? 1 : 2;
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
                    if (!shotUpg && upgHold >= 0.45f)
                    {
                        shotUpg = true;
                        CapturePng("08_Upgrade_BetweenWave_Real_9x16.png", 1080, 1920);
                        AddManifest("08_Upgrade_BetweenWave_Real_9x16.png", "Live Upgrade After W" + (gm.CurrentWaveIndex + 1), gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    if (!bought && upgHold >= 0.75f)
                    {
                        bought = true;
                        for (int k = 0; k < 3; k++)
                        {
                            var offers = gm.GetBetweenWaveOffers();
                            int idx = AutoplayPolicy.SelectBestUpgradeIndex(offers, gm.BattleGold, gm.WallHp / Mathf.Max(1f, gm.WallMaxHp));
                            if (idx >= 0) gm.TryBuyBetweenWaveOffer(offers[idx]);
                            else break;
                        }
                    }
                    if (upgHold >= 1.5f)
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
                    if (!shotWin && endHold >= 0.6f)
                    {
                        shotWin = true;
                        CapturePng("11_Victory_Real_9x16.png", 1080, 1920);
                        AddManifest("11_Victory_Real_9x16.png", "Live " + gm.CurrentState, gm);
                        gm.ExportRecordCardPng(Path.Combine(_outDir, "12_RecordCard_Real_9x16.png"));
                        AddManifest("12_RecordCard_Real_9x16.png", "Live RecordCard 9:16", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    if (endHold >= 2.2f) break;
                }

                yield return null;

                // Capture completely UNSTAGED high-res frames directly from this live match!
                if (gm.CurrentState == GameScreenState.Battle)
                {
                    int wIdx = gm.CurrentWaveIndex;
                    float wElapsed = (float)gm.BattleRealtime - gm.WaveStartBattleTime;
                    int alive = gm.Battlefield.ActiveEnemyCount;

                    if (!shotW1 && wIdx == 0 && wElapsed >= 6.5f)
                    {
                        shotW1 = true;
                        CapturePng("03_Wave1_Real_9x16.png", 1080, 1920);
                        AddManifest("03_Wave1_Real_9x16.png", "Live Wave 1", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotW2 && wIdx == 1 && (wElapsed >= 8.0f || alive >= 10))
                    {
                        shotW2 = true;
                        CapturePng("04_Wave2_Real_9x16.png", 1080, 1920);
                        AddManifest("04_Wave2_Real_9x16.png", "Live Wave 2", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotW3 && wIdx == 2 && (gm.WaveHadWallContact || gm.WaveWallHits > 0 || wElapsed >= 14.0f))
                    {
                        shotW3 = true;
                        CapturePng("05_Wave3_Pressure_Real_9x16.png", 1080, 1920);
                        AddManifest("05_Wave3_Pressure_Real_9x16.png", "Live Wave 3 Pressure", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotW4 && wIdx == 3 && (gm.WaveWallHits > 0 || wElapsed >= 13.0f))
                    {
                        shotW4 = true;
                        CapturePng("06_Wave4_Pressure_Real_9x16.png", 1080, 1920);
                        AddManifest("06_Wave4_Pressure_Real_9x16.png", "Live Wave 4 Pressure", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotW5 && wIdx == 4 && (gm.WaveWallHits > 0 || alive >= 12 || wElapsed >= 14.0f))
                    {
                        shotW5 = true;
                        CapturePng("07_Wave5_Chieftain_Pressure_Real_9x16.png", 1080, 1920);
                        AddManifest("07_Wave5_Chieftain_Pressure_Real_9x16.png", "Live Wave 5 Pressure", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotBossParry && wIdx == 5 && gm.BossActive && gm.BossTelegraphActive && gm.BossTelegraphProgress >= 0.32f)
                    {
                        shotBossParry = true;
                        CapturePng("09_Boss_Telegraph_Parry_Real_9x16.png", 1080, 1920);
                        AddManifest("09_Boss_Telegraph_Parry_Real_9x16.png", "Live Boss Telegraph+Parry", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    else if (!shotBossStunUlt && wIdx == 5 && gm.BossActive && (gm.BossStunRemaining > 0.3f || gm.BossParryCount > prevBossParry || gm.BossStunCount > prevBossStun))
                    {
                        shotBossStunUlt = true;
                        CapturePng("10_Boss_Stun_Ult_Real_9x16.png", 1080, 1920);
                        AddManifest("10_Boss_Stun_Ult_Real_9x16.png", "Live Boss Stun/Parry Result", gm);
                        ApplySafeAreasForSize(W, H);
                    }
                    prevBossParry = gm.BossParryCount;
                    prevBossStun = gm.BossStunCount;
                }

                WriteVideoFrame(W, H);
            }

            SafeAreaFitter.ClearCaptureResolutionOverride();
            int frames = _encodedFrames;
            StopFfmpegPipe();
            Time.captureFramerate = 0;
            Debug.Log($"[DotA2] VIDEO_DONE path={outPath} frames={frames} dur={frames / (float)FPS:0.0}s finalState={gm.CurrentState} wave={gm.CurrentWaveIndex + 1} hp={Mathf.CeilToInt(gm.WallHp)}/{Mathf.CeilToInt(gm.WallMaxHp)} gold={gm.BattleGold} bestChain={gm.Chain.BestChain} bossTele={gm.BossTelegraphCount} bossParry={gm.BossParryCount} bossStun={gm.BossStunCount}");
        }

        private void AddManifest(string file, string note, Game2GameManager gm)
        {
            var ic = CultureInfo.InvariantCulture;
            _manifestEntries.Add($"{{\"file\":\"{file}\",\"note\":\"{note}\",\"state\":\"{gm.CurrentState}\",\"wave\":{gm.CurrentWaveIndex + 1},\"timeSec\":{gm.BattleRealtime.ToString("0.0", ic)},\"hp\":{Mathf.CeilToInt(gm.WallHp)},\"hpMax\":{Mathf.CeilToInt(gm.WallMaxHp)},\"gold\":{gm.BattleGold},\"chain\":{gm.Chain.CurrentChain},\"bestChain\":{gm.Chain.BestChain},\"activeEnemies\":{gm.Battlefield.ActiveEnemyCount},\"activeEnemyLabels\":{gm.Battlefield.ActiveEnemyLabelCount},\"bossHp\":{Mathf.CeilToInt(gm.BossHp)},\"bossParry\":{gm.BossParryCount},\"bossStun\":{gm.BossStunCount}}}");
        }

        private void SpawnHordeForPerf(Game2GameManager gm, int count, bool includeBoss)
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
            try { if (File.Exists(FullFlagPath)) File.Delete(FullFlagPath); } catch { }
            try { if (File.Exists(SimOnlyFlagPath)) File.Delete(SimOnlyFlagPath); } catch { }
            if (_rt != null) _rt.Release();
            _pendingExitCode = code;
            EditorApplication.playModeStateChanged -= OnPlayModeExit;
            EditorApplication.playModeStateChanged += OnPlayModeExit;
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
