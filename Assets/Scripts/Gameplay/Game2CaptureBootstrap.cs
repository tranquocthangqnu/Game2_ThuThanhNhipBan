#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Game2.Core;
using Debug = UnityEngine.Debug;

namespace Game2.Gameplay
{
    /// <summary>
    /// Round 7 deterministic evidence harness (activated ONLY when Logs/RUN_CAPTURE.flag exists).
    /// Phase A: Clean Editor FPS/P95 benchmark on 24-enemy horde + Boss + Ultimate (NO PNG I/O, NO captureFramerate, NO ffmpeg).
    /// Phase B: High-res Round 7 PNG screenshots in Docs/Evidence/Vong7/ (Lobby safe area, sub-screens, mechanics, Boss, modals).
    /// Phase C: ONE continuous uncut real-match video covering ALL 6 waves + Boss + Victory/Defeat (720x1280 @ exact 30 FPS),
    ///          plus live screenshots captured straight from the real match (Wave 1, Upgrade 1 + after buy, Wave 2-3, Wave 4-5, Ultimate).
    /// </summary>
    public class Game2CaptureBootstrap : MonoBehaviour
    {
        private static string FlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_CAPTURE.flag");
        private const string FfmpegPath = @"C:\Windows\System32\ffmpeg.exe";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckAndAttach()
        {
            if (!File.Exists(FlagPath)) return;
            var go = new GameObject("Game2CaptureBootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<Game2CaptureBootstrap>();
        }

        private string _evidenceDir;
        private Camera _cam;
        private RenderTexture _rt;
        private Texture2D _tex;
        private SafeAreaFitter[] _safeAreas;

        private Process _ffmpegProc;
        private Stream _ffmpegStdin;
        private int _encodedFrames;

        private IEnumerator Start()
        {
            _evidenceDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "Vong7");
            Directory.CreateDirectory(_evidenceDir);

            yield return null;
            yield return null;
            yield return null;

            var gm = FindAnyObjectByType<Game2GameManager>();
            var ui = FindAnyObjectByType<Game2UIController>();
            if (gm == null)
            {
                Debug.LogError("[CaptureBootstrap] Game2GameManager not found!");
                FinishAndExit(1);
                yield break;
            }

            _cam = gm.MainCamera != null ? gm.MainCamera : Camera.main;
            if (_cam == null)
            {
                Debug.LogError("[CaptureBootstrap] MainCamera not found!");
                FinishAndExit(1);
                yield break;
            }
            _safeAreas = FindObjectsByType<SafeAreaFitter>(FindObjectsSortMode.None);

            // =========================================================================
            // PHASE A — CLEAN EDITOR PERFORMANCE BENCHMARK (24-ENEMY + BOSS + ULTIMATE)
            // NO PNG disk I/O, NO Time.captureFramerate, NO ffmpeg encoding!
            // =========================================================================
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 3);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 3);
            SpawnDenseHorde(gm, 24, includeBoss: true);
            gm.Chain.SetChainForTest(50);

            var cleanSamples = new List<float>(450);
            float benchT = 0f;
            float nextTap = 0.25f;
            bool castBenchUlt = false;
            int peakActiveDuringBench = gm.Battlefield.ActiveEnemyCount;

            while (benchT < 5.0f)
            {
                float dt = Time.unscaledDeltaTime;
                benchT += dt;
                nextTap -= dt;
                if (dt > 0f && dt < 0.5f) cleanSamples.Add(dt * 1000f);
                if (gm.Battlefield.ActiveEnemyCount > peakActiveDuringBench)
                    peakActiveDuringBench = gm.Battlefield.ActiveEnemyCount;

                if (!castBenchUlt && benchT >= 2.0f)
                {
                    castBenchUlt = true;
                    gm.TryCastUltimate();
                }

                if (nextTap <= 0f)
                {
                    gm.TriggerDeterministicTap(RhythmGrade.Great);
                    nextTap = gm.Config.rhythmCycleSeconds;
                }
                yield return null;
            }

            cleanSamples.Sort();
            float sum = 0f;
            for (int i = 0; i < cleanSamples.Count; i++) sum += cleanSamples[i];
            float avgMs = cleanSamples.Count > 0 ? sum / cleanSamples.Count : 16.6f;
            float p95Ms = cleanSamples.Count > 0 ? cleanSamples[Mathf.Clamp(Mathf.FloorToInt(cleanSamples.Count * 0.95f), 0, cleanSamples.Count - 1)] : 16.6f;
            Debug.Log($"[CaptureBootstrap] CLEAN_PERF Samples={cleanSamples.Count} FPS={1000f / Mathf.Max(0.1f, avgMs):0.0} P95={p95Ms:0.00}ms Avg={avgMs:0.00}ms BenchPeakE={peakActiveDuringBench} MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");

            // =========================================================================
            // PHASE B — LOBBY, SAFE AREA, SUB-SCREENS, MECHANICS & MODALS
            // =========================================================================
            // 1-3. Lobby at 3 aspect ratios with real safe area padding
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "01_Lobby_SafeArea_9x16.png"), 1080, 1920);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "02_Lobby_SafeArea_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "03_Lobby_SafeArea_9x20.png"), 1080, 2400);

            // 4. Tap locked nav item in Lobby (real button click showing unlock toast)
            var nav4 = GameObject.Find("Nav_4");
            if (nav4 != null && nav4.TryGetComponent<Button>(out var nav4Btn))
                nav4Btn.onClick.Invoke();
            else if (ui != null)
                ui.ShowLockedToastForCapture("Nhiệm vụ: Mở khi hoàn thành Chương 1");
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "04_Lobby_LockedItem_Toast_9x19_5.png"), 1080, 2340);

            // 5. Character / Gun screen (9:19.5)
            gm.SetScreen(GameScreenState.Character);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "05_Character_Gun_9x19_5.png"), 1080, 2340);

            // 6. Tower / Wall screen (9:19.5)
            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "06_Tower_Wall_9x19_5.png"), 1080, 2340);

            // 7. Chapter Map screen (9:19.5)
            gm.SetScreen(GameScreenState.ChapterMap);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07_Chapter_Map_9x19_5.png"), 1080, 2340);

            // 10b & 10c. Dense battle framing verification at 9:19.5 and 9:20 (both towers visible)
            gm.StartNewBattle();
            gm.SetBattleStateForCapture(320, 0.88f, 8f);
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 2);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 2);
            SpawnDenseHorde(gm, 22, includeBoss: false);
            gm.Chain.SetChainForTest(12);
            gm.TickBattle(0.08f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10b_Gameplay_BothTowers_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10c_Gameplay_BothTowers_9x20.png"), 1080, 2400);

            // 12. GOOD (+1 chain)
            gm.Chain.SetChainForTest(6);
            var gRes = gm.TriggerDeterministicTap(RhythmGrade.Good);
            Debug.Log($"[CaptureBootstrap] DET_GOOD accepted={gRes.Accepted} grade={gRes.Grade} deltaMs={gRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "12_Good_Plus1Chain_9x16.png"), 1080, 1920);

            // 13. GREAT (+2 chain)
            gm.Chain.SetChainForTest(24);
            SpawnDenseHorde(gm, 18, includeBoss: false);
            var grRes = gm.TriggerDeterministicTap(RhythmGrade.Great);
            Debug.Log($"[CaptureBootstrap] DET_GREAT accepted={grRes.Accepted} grade={grRes.Grade} deltaMs={grRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "13_Great_Plus2Chain_9x16.png"), 1080, 1920);

            // 14. MISS (-3 chain + 0.4s Overheat!)
            gm.Chain.SetChainForTest(15);
            SpawnDenseHorde(gm, 16, includeBoss: false);
            var mRes = gm.TriggerDeterministicTap(RhythmGrade.Miss);
            Debug.Log($"[CaptureBootstrap] DET_MISS accepted={mRes.Accepted} grade={mRes.Grade} deltaMs={mRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain} overheat={gm.Rhythm.IsOverheated(gm.BattleRealtime)}");
            yield return WaitSeconds(0.08f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "14_Miss_Minus3Chain_Overheat_9x16.png"), 1080, 1920);

            // 15. Shield Break by GREAT
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Chain.SetChainForTest(10);
            gm.BeginWave(2);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -2.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 2.1f, -2.1f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), -1.3f, -3.2f);
            var shield = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 0.0f, -1.2f);
            gm.TickBattle(0.05f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(shield, 150f, RhythmGrade.Great, isHero: true);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "15_ShieldBreak_Great_9x16.png"), 1080, 1920);

            // 16. Explosive Chain Reaction
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Chain.SetChainForTest(12);
            gm.Battlefield.ClearAllDynamicEntities();
            var exp = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -1.4f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.2f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.2f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 0.0f, -2.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -2.9f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 2.2f, -2.9f);
            gm.TickBattle(0.04f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(exp, 300f, RhythmGrade.Great, isHero: true);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "16_Explosive_ChainReaction_9x16.png"), 1080, 1920);

            // 18. Wall Low HP Warning (<=30% HP, closed lower wall + climbing contact shadows)
            gm.SetBattleStateForCapture(550, 0.28f, 8f);
            gm.Battlefield.ClearAllDynamicEntities();
            var a1 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.2f, Game2Battlefield.WallTopY);
            var a2 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.2f, Game2Battlefield.WallTopY);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -1.6f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 1.6f, -2.3f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.0f, 1.55f);
            gm.ApplyWallDamage(75f, new Vector3(a1.X, Game2Battlefield.WallTopY + 0.35f, 0f));
            gm.Battlefield.SpawnFx("fx_wall_spark", new Vector3(a2.X, Game2Battlefield.WallTopY + 0.32f, 0f), 0.45f, 0.45f, 0.90f, Color.white);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "18_Wall_LowHP_Warning_9x16.png"), 1080, 1920);

            // 19-21. Boss 3 Distinct States — full dragon body, grounded wall-foot telegraph, 3-Great stun
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 2);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 2);
            gm.SetBattleStateForCapture(600, 0.78f, 0f);
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5);
            EnemyUnit boss = null;
            for (int i = 0; i < 60 && boss == null; i++)
            {
                gm.TickBattle(0.05f);
                var pool = gm.Battlefield.EnemyPool;
                for (int k = 0; k < pool.Count; k++)
                    if (pool[k].Active && pool[k].Def.kind == EnemyKind.Boss) { boss = pool[k]; break; }
            }
            if (boss != null)
            {
                boss.X = 0f;
                boss.Y = -2.35f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ResetBossTelegraphForCapture();
                gm.Battlefield.TickVisuals(0.01f, boss, 0.45f, true, false, 0f);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "19_Boss_Appear_FullBody_9x16.png"), 1080, 1920);

            if (boss != null && boss.Active)
            {
                boss.X = 0f;
                boss.Y = -2.35f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ForceBossTelegraphForCapture(0.68f);
                gm.Battlefield.TickVisuals(0.01f, boss, 0.45f, true, false, 0f);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "20_Boss_Telegraph_Weakpoint_9x16.png"), 1080, 1920);

            if (boss != null && boss.Active)
            {
                boss.X = 0f;
                boss.Y = -2.35f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
                gm.Battlefield.TickVisuals(0.01f, boss, 0.45f, true, false, 0f);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "21_Boss_Stunned_3Great_9x16.png"), 1080, 1920);

            // 22. Pause 9:19.5 + real freeze verification
            gm.TogglePause();
            yield return WaitFrames(3);
            double pausedBattleTime = gm.BattleRealtime;
            float pausedBossY = boss != null ? boss.Y : 0f;
            CaptureCameraToPng(Path.Combine(_evidenceDir, "22_Pause_9x19_5.png"), 1080, 2340);
            yield return WaitSeconds(0.55f);
            bool freezeOk = Mathf.Abs((float)(gm.BattleRealtime - pausedBattleTime)) < 0.0001f
                && (boss == null || Mathf.Abs(boss.Y - pausedBossY) < 0.0001f);
            Debug.Log($"[CaptureBootstrap] PAUSE_FREEZE_VERIFIED={(freezeOk ? "TRUE" : "FALSE")} dt={gm.BattleRealtime - pausedBattleTime:0.0000} dy={(boss != null ? boss.Y - pausedBossY : 0f):0.0000}");

            // 23. Settings 9:19.5
            gm.OpenSettings();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "23_Settings_9x19_5.png"), 1080, 2340);
            gm.CloseSettings();

            // 24. Victory 9:19.5
            gm.Chain.Reset();
            for (int i = 0; i < 42; i++) gm.Chain.ApplyGrade(RhythmGrade.Great);
            for (int i = 0; i < 18; i++) gm.Chain.ApplyGrade(RhythmGrade.Good);
            for (int i = 0; i < 4; i++) gm.Chain.ApplyGrade(RhythmGrade.Miss);
            gm.SetBattleStateForCapture(950, 0.92f, 0f);
            gm.TriggerVictoryWithRewards();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "24_Victory_9x19_5.png"), 1080, 2340);

            // 25. Defeat 9:19.5
            gm.Chain.Reset();
            for (int i = 0; i < 19; i++) gm.Chain.ApplyGrade(RhythmGrade.Great);
            for (int i = 0; i < 14; i++) gm.Chain.ApplyGrade(RhythmGrade.Good);
            for (int i = 0; i < 7; i++) gm.Chain.ApplyGrade(RhythmGrade.Miss);
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "25_Defeat_9x19_5.png"), 1080, 2340);

            // =========================================================================
            // PHASE C — ONE CONTINUOUS UNCUT REAL-MATCH VIDEO (ALL 6 WAVES + BOSS + RESULT)
            // ZERO wave skips, ZERO _battleRealtime warps, ZERO test spawns, ZERO dmg cheats!
            // =========================================================================
            string mainVideoPath = Path.Combine(_evidenceDir, "Game2_Vong7_RealMatch_6Waves_Boss_30fps_9x16.mp4");
            yield return StartCoroutine(RecordFullSixWaveMatchVideo(gm, mainVideoPath));

            Time.captureFramerate = 0;
            SafeAreaFitter.ClearCaptureResolutionOverride();
            Debug.Log($"[CaptureBootstrap] ALL DONE! MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");
            FinishAndExit(0);
        }

        private void SpawnDenseHorde(Game2GameManager gm, int count, bool includeBoss)
        {
            gm.Battlefield.ClearAllDynamicEntities();
            float[] lanes = { -2.8f, -1.9f, -0.95f, 0.0f, 0.95f, 1.9f, 2.8f };
            int spawned = 0;

            if (includeBoss)
            {
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Boss), 0f, -1.8f);
                spawned++;
            }

            EnemyKind[] climbers = { EnemyKind.Normal, EnemyKind.Fast, EnemyKind.Shield, EnemyKind.Fast };
            float[] climbX = { -2.3f, -0.8f, 0.85f, 2.3f };
            float[] climbY = { 1.35f, 2.15f, 1.55f, 2.35f };
            for (int i = 0; i < climbers.Length && spawned < count; i++, spawned++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(climbers[i]), climbX[i], climbY[i]);

            EnemyKind[] pattern =
            {
                EnemyKind.Armor, EnemyKind.Normal, EnemyKind.Fast, EnemyKind.Shield,
                EnemyKind.Explosive, EnemyKind.Normal, EnemyKind.Armor, EnemyKind.Fast
            };
            for (int row = 0; spawned < count && row < 4; row++)
            {
                float yBase = -0.35f - row * 1.15f;
                for (int col = 0; col < 5 && spawned < count; col++, spawned++)
                {
                    int li = (col + (row % 2)) % lanes.Length;
                    float x = lanes[li] + ((row % 2 == 0) ? -0.12f : 0.12f);
                    float y = yBase + ((col % 2 == 0) ? 0.18f : -0.18f);
                    var kind = pattern[spawned % pattern.Length];
                    gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(kind), x, Mathf.Clamp(y, -3.6f, 0.4f));
                }
            }
        }

        private void LogWaveStat(Game2GameManager gm, int waveIdx, int boughtThisBreak, float goldEnd)
        {
            float dur = Mathf.Max(0f, (float)gm.BattleRealtime - gm.WaveStartBattleTime);
            Debug.Log($"[CaptureBootstrap] WAVE_STAT wave={waveIdx + 1} spawned={gm.WaveSpawnedCount}/{gm.WaveTotalCount} peakAlive={gm.WavePeakConcurrent} duration={dur:0.0}s firstKill={gm.WaveFirstKillTime:0.0}s kills={gm.WaveKillCount} avgKillY={gm.WaveAvgKillY:0.00} wallHits={gm.WaveWallHits} expChains={gm.WaveExplosiveChains} wallHpEnd={Mathf.CeilToInt(gm.WallHp)}/{Mathf.CeilToInt(gm.WallMaxHp)} goldEnd={Mathf.RoundToInt(goldEnd)} bought={boughtThisBreak}");
        }

        private IEnumerator RecordFullSixWaveMatchVideo(Game2GameManager gm, string outPath)
        {
            const int W = 720, H = 1280, FPS = 30;
            if (!StartFfmpegPipe(outPath, W, H, FPS))
            {
                Debug.LogError("[CaptureBootstrap] Failed to start ffmpeg for main 6-wave video!");
                yield break;
            }

            Time.captureFramerate = FPS;
            ApplySafeAreasForSize(W, H);
            gm.ShowLobbyDemoStand();
            Debug.Log($"[CaptureBootstrap] VIDEO_STARTED Path={outPath} Size={W}x{H} FPS={FPS}");

            float elapsed = 0f;
            float upgradeHold = 0f;
            float endHold = 0f;
            int upgradesBought = 0;
            int boughtThisBreak = 0;
            bool boughtInCurrentUpgrade = false;
            bool capturedW1Mid = false;
            bool capturedUpg1Before = false;
            bool capturedUpg1After = false;
            bool capturedW23Density = false;
            bool capturedW45Pressure = false;
            bool capturedRealUlt = false;
            float realUltSnapTimer = -1f;
            int lastWaveLogged = -1;
            int lastWaveSeen = -1;
            int maxWaveReached = 0;
            int lastTappedCycle = -999;
            int plannedGoodCount = 0;
            int plannedMissCount = 0;
            int realUltCasts = 0;
            bool startedBattle = false;
            int tapIndex = 0;

            const float HardCapSeconds = 230.0f; // safety cap (~3m50s)

            while (elapsed < HardCapSeconds)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                if (!startedBattle && elapsed >= 2.0f)
                {
                    startedBattle = true;
                    gm.StartNewBattle();
                    lastTappedCycle = -999;
                    lastWaveSeen = 0;
                    maxWaveReached = 1;
                }
                else if (gm.CurrentState == GameScreenState.Battle)
                {
                    if (gm.CurrentWaveIndex != lastWaveSeen)
                    {
                        lastWaveSeen = gm.CurrentWaveIndex;
                        if (lastWaveSeen + 1 > maxWaveReached) maxWaveReached = lastWaveSeen + 1;
                    }

                    // Capture authentic high-res screenshots directly from the real match
                    if (!capturedW1Mid && gm.CurrentWaveIndex == 0 && gm.BattleRealtime >= 4.0f && gm.Battlefield.ActiveEnemyCount >= 4)
                    {
                        capturedW1Mid = true;
                        CaptureCameraToPng(Path.Combine(_evidenceDir, "08_Wave1_MidCourtyard_NoHudOverlap_9x16.png"), 1080, 1920);
                        Debug.Log($"[CaptureBootstrap] REAL_SHOT_W1 t={gm.BattleRealtime:0.0}s active={gm.Battlefield.ActiveEnemyCount} gold={gm.BattleGold}");
                    }
                    if (!capturedW23Density && (gm.CurrentWaveIndex == 1 || gm.CurrentWaveIndex == 2) && gm.Battlefield.ActiveEnemyCount >= 7)
                    {
                        capturedW23Density = true;
                        CaptureCameraToPng(Path.Combine(_evidenceDir, "10_Wave2_3_RealDensity_MultiLane_9x16.png"), 1080, 1920);
                        Debug.Log($"[CaptureBootstrap] REAL_SHOT_W23 wave={gm.CurrentWaveIndex + 1} active={gm.Battlefield.ActiveEnemyCount}");
                    }
                    if (!capturedW45Pressure && (gm.CurrentWaveIndex == 3 || gm.CurrentWaveIndex == 4) && gm.Battlefield.ActiveEnemyCount >= 6)
                    {
                        bool hasHighUnit = false;
                        var pool = gm.Battlefield.EnemyPool;
                        for (int i = 0; i < pool.Count; i++)
                            if (pool[i].Active && pool[i].Y >= Game2Battlefield.WallFootY - 0.5f) { hasHighUnit = true; break; }
                        if (hasHighUnit)
                        {
                            capturedW45Pressure = true;
                            CaptureCameraToPng(Path.Combine(_evidenceDir, "11_Wave4_5_WallPressure_Climbing_9x16.png"), 1080, 1920);
                            Debug.Log($"[CaptureBootstrap] REAL_SHOT_W45 wave={gm.CurrentWaveIndex + 1} active={gm.Battlefield.ActiveEnemyCount} wallHp={Mathf.CeilToInt(gm.WallHp)}");
                        }
                    }

                    if (realUltSnapTimer > 0f)
                    {
                        realUltSnapTimer -= dt;
                        if (realUltSnapTimer <= 0f && !capturedRealUlt)
                        {
                            capturedRealUlt = true;
                            CaptureCameraToPng(Path.Combine(_evidenceDir, "17_Ultimate_RealMatch_9x16.png"), 1080, 1920);
                            Debug.Log($"[CaptureBootstrap] REAL_SHOT_ULT wave={gm.CurrentWaveIndex + 1} active={gm.Battlefield.ActiveEnemyCount}");
                        }
                    }

                    // Cast REAL Ultimate as soon as 50 chain reached & >= 3 enemies alive (or Boss active!)
                    if (gm.Chain.CanUseUltimate && (gm.Battlefield.ActiveEnemyCount >= 3 || gm.BossActive))
                    {
                        if (gm.TryCastUltimate())
                        {
                            realUltCasts++;
                            if (!capturedRealUlt && realUltSnapTimer < 0f)
                                realUltSnapTimer = 0.14f;
                        }
                    }
                    else if (gm.CurrentTarget != null && gm.CurrentTarget.Active && !gm.Rhythm.IsOverheated(gm.BattleRealtime))
                    {
                        float bp = gm.Rhythm.GetBeatProgress01(gm.BattleRealtime);
                        float msFromBeatStart = bp * gm.Rhythm.CycleSeconds * 1000f;
                        float deltaMs = gm.Rhythm.GetDeltaMsToNearestBeat(gm.BattleRealtime, out int cyc);

                        if (cyc != lastTappedCycle)
                        {
                            bool wantMiss = (plannedMissCount == 0 && tapIndex >= 10) || (plannedMissCount == 1 && tapIndex >= 36);
                            bool wantGood = !wantMiss && ((plannedGoodCount == 0 && tapIndex >= 4) || (plannedGoodCount == 1 && tapIndex >= 18) || (plannedGoodCount == 2 && tapIndex >= 44));

                            if (wantMiss)
                            {
                                if (msFromBeatStart >= 235f && msFromBeatStart <= 300f)
                                {
                                    lastTappedCycle = cyc;
                                    gm.OnRhythmTap();
                                    plannedMissCount++;
                                    tapIndex++;
                                }
                            }
                            else if (wantGood)
                            {
                                if (msFromBeatStart >= 118f && msFromBeatStart <= 178f)
                                {
                                    lastTappedCycle = cyc;
                                    gm.OnRhythmTap();
                                    plannedGoodCount++;
                                    tapIndex++;
                                }
                            }
                            else if (deltaMs <= 42f)
                            {
                                lastTappedCycle = cyc;
                                gm.OnRhythmTap();
                                tapIndex++;
                            }
                        }
                    }
                }
                else if (gm.CurrentState == GameScreenState.Upgrade)
                {
                    if (upgradeHold <= 0.001f)
                    {
                        boughtThisBreak = 0;
                        boughtInCurrentUpgrade = false;
                        if (gm.CurrentWaveIndex == 0 && !capturedUpg1Before)
                        {
                            capturedUpg1Before = true;
                            bool dirty = gm.Battlefield.HasActiveFloatingFeedback();
                            Debug.Log($"[CaptureBootstrap] UPGRADE_POPUPS_CLEAN={(dirty ? "FALSE" : "TRUE")} wave1Gold={gm.BattleGold}");
                            CaptureCameraToPng(Path.Combine(_evidenceDir, "09_Upgrade_AfterWave1_RealGold_CleanBg_9x16.png"), 1080, 1920);
                        }
                    }

                    upgradeHold += dt;
                    if (!boughtInCurrentUpgrade && upgradeHold >= 1.6f)
                    {
                        boughtInCurrentUpgrade = true;
                        var offers = gm.GetBetweenWaveOffers();
                        bool bought = false;
                        // Prefer Cannon/Tower upgrade first, then Hero damage, then any affordable offer
                        for (int i = 0; i < offers.Count; i++)
                        {
                            if (offers[i].Kind == BetweenWaveOfferKind.TowerBuildOrUpgrade && offers[i].RemainingPurchases > 0 && gm.BattleGold >= offers[i].Cost)
                            {
                                bought = gm.TryBuyBetweenWaveOffer(offers[i]);
                                if (bought) { upgradesBought++; boughtThisBreak++; break; }
                            }
                        }
                        if (!bought)
                        {
                            for (int i = 0; i < offers.Count; i++)
                            {
                                if (offers[i].RemainingPurchases > 0 && gm.BattleGold >= offers[i].Cost)
                                {
                                    bought = gm.TryBuyBetweenWaveOffer(offers[i]);
                                    if (bought) { upgradesBought++; boughtThisBreak++; break; }
                                }
                            }
                        }
                        if (gm.CurrentWaveIndex == 0 && !capturedUpg1After)
                        {
                            capturedUpg1After = true;
                            CaptureCameraToPng(Path.Combine(_evidenceDir, "09b_Upgrade_AfterBuy_LowGold_9x16.png"), 1080, 1920);
                            Debug.Log($"[CaptureBootstrap] REAL_SHOT_UPG1_AFTER bought={bought} goldLeft={gm.BattleGold}");
                        }
                    }
                    if (upgradeHold >= 2.8f)
                    {
                        if (lastWaveLogged != gm.CurrentWaveIndex)
                        {
                            lastWaveLogged = gm.CurrentWaveIndex;
                            LogWaveStat(gm, gm.CurrentWaveIndex, boughtThisBreak, gm.BattleGold);
                        }
                        upgradeHold = 0f;
                        gm.StartNextWaveEarly();
                    }
                }
                else if (gm.CurrentState == GameScreenState.Victory || gm.CurrentState == GameScreenState.Defeat)
                {
                    if (lastWaveLogged != gm.CurrentWaveIndex)
                    {
                        lastWaveLogged = gm.CurrentWaveIndex;
                        LogWaveStat(gm, gm.CurrentWaveIndex, 0, gm.BattleGold);
                    }
                    endHold += dt;
                    if (endHold >= 2.5f) break;
                }

                yield return null;
                try
                {
                    WriteVideoFrame(W, H, applySafePerFrame: false);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[CaptureBootstrap] WriteVideoFrame error at frame {_encodedFrames}: {ex}");
                    break;
                }
                if (_encodedFrames % 300 == 0 && _encodedFrames > 0)
                {
                    Debug.Log($"[CaptureBootstrap] VIDEO_PROGRESS frames={_encodedFrames} t={elapsed:0.0}s state={gm.CurrentState} wave={gm.CurrentWaveIndex + 1} alive={gm.Battlefield.ActiveEnemyCount} wallHp={Mathf.CeilToInt(gm.WallHp)} gold={gm.BattleGold}");
                }
            }

            RestoreSafeAreas();
            int frames = _encodedFrames;
            StopFfmpegPipe();
            Time.captureFramerate = 0;

            Debug.Log($"[CaptureBootstrap] MAIN_VIDEO_DONE Path={outPath} Frames={frames} Duration={frames / (float)FPS:0.00}s FPS={FPS} WavesReached={maxWaveReached} WallHpFinal={Mathf.CeilToInt(gm.WallHp)}/{Mathf.CeilToInt(gm.WallMaxHp)} RealGreat={gm.Chain.GreatCount} RealGood={gm.Chain.GoodCount} RealMiss={gm.Chain.MissCount} BestChain={gm.Chain.BestChain} RealShieldBreaks={gm.RealShieldBreaks} RealUpgradesBought={upgradesBought} RealUltCasts={realUltCasts} FinalState={gm.CurrentState}");
        }

        private bool StartFfmpegPipe(string outPath, int w, int h, int fps)
        {
            if (File.Exists(outPath)) File.Delete(outPath);
            _encodedFrames = 0;
            PrepareRenderTarget(w, h);

            var psi = new ProcessStartInfo
            {
                FileName = FfmpegPath,
                Arguments = $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {fps} -i - -vf vflip -c:v libx264 -preset fast -crf 23 -pix_fmt yuv420p -movflags +faststart \"{outPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };

            _ffmpegProc = Process.Start(psi);
            if (_ffmpegProc == null) return false;
            _ffmpegStdin = _ffmpegProc.StandardInput.BaseStream;
            return true;
        }

        private void ApplySafeAreasForSize(int w, int h)
        {
            SafeAreaFitter.SetCaptureResolutionOverride(w, h);
            if (_safeAreas == null) return;
            for (int i = 0; i < _safeAreas.Length; i++)
                if (_safeAreas[i] != null) _safeAreas[i].Apply();
        }

        private void RestoreSafeAreas()
        {
            SafeAreaFitter.ClearCaptureResolutionOverride();
            if (_safeAreas == null) return;
            for (int i = 0; i < _safeAreas.Length; i++)
                if (_safeAreas[i] != null) _safeAreas[i].Apply();
        }

        private void WriteVideoFrame(int w, int h, bool applySafePerFrame = true)
        {
            if (_ffmpegStdin == null || _cam == null || _ffmpegProc == null || _ffmpegProc.HasExited) return;
            PrepareRenderTarget(w, h);

            float prevOrtho = _cam.orthographicSize;
            var prevTarget = _cam.targetTexture;
            var prevActive = RenderTexture.active;

            if (applySafePerFrame) ApplySafeAreasForSize(w, h);
            _cam.targetTexture = _rt;
            Game2Battlefield.FitCameraToAspect(_cam, (float)w / h);
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply(false);

            _cam.targetTexture = prevTarget;
            _cam.orthographicSize = prevOrtho;
            RenderTexture.active = prevActive;
            if (applySafePerFrame) RestoreSafeAreas();

            byte[] raw = _tex.GetRawTextureData();
            _ffmpegStdin.Write(raw, 0, raw.Length);
            _encodedFrames++;
        }

        private void StopFfmpegPipe()
        {
            try
            {
                if (_ffmpegStdin != null)
                {
                    _ffmpegStdin.Flush();
                    _ffmpegStdin.Close();
                    _ffmpegStdin = null;
                }
                if (_ffmpegProc != null)
                {
                    _ffmpegProc.WaitForExit(30000);
                    Debug.Log($"[CaptureBootstrap] ffmpeg exit code={_ffmpegProc.ExitCode}");
                    _ffmpegProc.Dispose();
                    _ffmpegProc = null;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CaptureBootstrap] ffmpeg shutdown error: {ex.Message}");
            }
        }

        private void PrepareRenderTarget(int w, int h)
        {
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            if (_rt != null) _rt.Release();
            if (_tex != null) Destroy(_tex);
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            _tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        }

        private void CaptureCameraToPng(string path, int w, int h)
        {
            PrepareRenderTarget(w, h);
            float prevOrtho = _cam.orthographicSize;
            var prevTarget = _cam.targetTexture;
            var prevActive = RenderTexture.active;

            ApplySafeAreasForSize(w, h);
            _cam.targetTexture = _rt;
            Game2Battlefield.FitCameraToAspect(_cam, (float)w / h);
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply();

            _cam.targetTexture = prevTarget;
            _cam.orthographicSize = prevOrtho;
            RenderTexture.active = prevActive;
            RestoreSafeAreas();
            Canvas.ForceUpdateCanvases();

            File.WriteAllBytes(path, _tex.EncodeToPNG());
        }

        private IEnumerator WaitFrames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private IEnumerator WaitSeconds(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private void FinishAndExit(int code)
        {
            Time.captureFramerate = 0;
            SafeAreaFitter.ClearCaptureResolutionOverride();
            StopFfmpegPipe();
            try { if (File.Exists(FlagPath)) File.Delete(FlagPath); } catch { }
            if (_rt != null) _rt.Release();
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(code);
        }
    }
}
#endif
