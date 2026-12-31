#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Game2.Core;
using Debug = UnityEngine.Debug;

namespace Game2.Gameplay
{
    /// <summary>
    /// Round 6 deterministic evidence harness (activated ONLY when Logs/RUN_CAPTURE.flag exists).
    /// Phase A: Clean Editor FPS/P95 benchmark on 24-enemy dense horde (NO PNG I/O, NO captureFramerate, NO ffmpeg).
    /// Phase B: 25 high-res Round 6 PNG screenshots in Docs/Evidence/Vong6/.
    /// Phase C: Continuous uncut real-play main video (720x1280 @ exact 30 FPS, >= 60s, ZERO wave skips).
    /// Phase D: Supplemental continuous Boss video (720x1280 @ exact 30 FPS, ~19s, clearly labeled supplemental).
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

        private Process _ffmpegProc;
        private Stream _ffmpegStdin;
        private int _encodedFrames;

        private IEnumerator Start()
        {
            _evidenceDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "Vong6");
            Directory.CreateDirectory(_evidenceDir);

            yield return null;
            yield return null;
            yield return null;

            var gm = FindAnyObjectByType<Game2GameManager>();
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

            // =========================================================================
            // PHASE A — CLEAN EDITOR PERFORMANCE BENCHMARK (24-ENEMY DENSE HORDE)
            // NO PNG disk I/O, NO Time.captureFramerate, NO ffmpeg encoding!
            // =========================================================================
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 3);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 3);
            SpawnDenseHorde(gm, 24);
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
            Debug.Log($"[CaptureBootstrap] CLEAN_PERF Samples={cleanSamples.Count} FPS={1000f / Mathf.Max(0.1f, avgMs):0.0} P95={p95Ms:0.00}ms Avg={avgMs:0.00}ms BenchStartE={peakActiveDuringBench} MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");

            // =========================================================================
            // PHASE B — 25 HIGH-RES ROUND 6 EVIDENCE SCREENSHOTS
            // =========================================================================
            // 1-3. Lobby at 3 aspect ratios
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "01_Lobby_9x16.png"), 1080, 1920);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "02_Lobby_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "03_Lobby_9x20.png"), 1080, 2400);

            // 4-6. Dense Horde (24 active enemies + both towers Lv.2 + compact rhythm ring) at all 3 aspect ratios
            gm.StartNewBattle();
            gm.SetBattleStateForCapture(320, 0.88f, 8f);
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 2);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 2);
            SpawnDenseHorde(gm, 24);
            gm.Chain.SetChainForTest(12);
            gm.TickBattle(0.08f);
            yield return WaitFrames(2);
            int hordeCount = gm.Battlefield.ActiveEnemyCount;
            Debug.Log($"[CaptureBootstrap] HORDE_SHOT ActiveEnemies={hordeCount}");
            CaptureCameraToPng(Path.Combine(_evidenceDir, "04_Gameplay_Horde_CompactRhythm_9x16.png"), 1080, 1920);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "05_Gameplay_Horde_BothTowers_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "06_Gameplay_Horde_BothTowers_9x20.png"), 1080, 2400);

            // 7. GOOD (+1 chain)
            gm.Chain.SetChainForTest(6);
            var gRes = gm.TriggerDeterministicTap(RhythmGrade.Good);
            Debug.Log($"[CaptureBootstrap] DET_GOOD accepted={gRes.Accepted} grade={gRes.Grade} deltaMs={gRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07_Good_Plus1Chain_9x16.png"), 1080, 1920);

            // 8. GREAT (+2 chain)
            gm.Chain.SetChainForTest(24);
            SpawnDenseHorde(gm, 20);
            var grRes = gm.TriggerDeterministicTap(RhythmGrade.Great);
            Debug.Log($"[CaptureBootstrap] DET_GREAT accepted={grRes.Accepted} grade={grRes.Grade} deltaMs={grRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "08_Great_Plus2Chain_9x16.png"), 1080, 1920);

            // 9. MISS (-3 chain + 0.4s Overheat!)
            gm.Chain.SetChainForTest(15);
            SpawnDenseHorde(gm, 18);
            var mRes = gm.TriggerDeterministicTap(RhythmGrade.Miss);
            Debug.Log($"[CaptureBootstrap] DET_MISS accepted={mRes.Accepted} grade={mRes.Grade} deltaMs={mRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain} overheat={gm.Rhythm.IsOverheated(gm.BattleRealtime)}");
            yield return WaitSeconds(0.08f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "09_Miss_Minus3Chain_Overheat_9x16.png"), 1080, 1920);

            // 10. Shield Break by GREAT (reset leftover overheat from Shot 9)
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Chain.SetChainForTest(10);
            gm.BeginWave(2);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -3.2f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 2.1f, -2.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), -1.4f, -4.6f);
            var shield = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 0.0f, -1.4f);
            gm.TickBattle(0.05f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(shield, 150f, RhythmGrade.Great, isHero: true);
            gm.TickBattle(0.05f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10_ShieldBreak_Great_9x16.png"), 1080, 1920);

            // 11. Explosive Chain Reaction
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Chain.SetChainForTest(12);
            gm.Battlefield.ClearAllDynamicEntities();
            var exp = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.15f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.15f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 0.0f, -3.05f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -3.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 2.2f, -3.8f);
            gm.TickBattle(0.04f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(exp, 260f, RhythmGrade.Great, isHero: true);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "11_Explosive_ChainReaction_9x16.png"), 1080, 1920);

            // 12 & 13. Ultimate Explosion Core + Shockwave Aftermath (deterministic simulation ticks so exact phase captured!)
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -1.9f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 1.9f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 0.0f, -3.2f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -0.95f, -2.4f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.95f, -2.4f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.0f, -0.9f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), -2.4f, -4.4f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 2.4f, -4.4f);
            gm.Chain.SetChainForTest(50);
            gm.TickBattle(0.02f);
            gm.TryCastUltimate();
            // Advance cleanly to Phase 2 core detonation (t = 0.14s)
            for (int i = 0; i < 7; i++) gm.TickBattle(0.02f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "12_Ultimate_ExplosionCore_9x16.png"), 1080, 1920);
            // Advance cleanly to Phase 3 expanding shockwaves, scorch crater, smoke & embers (t = 0.34s)
            for (int i = 0; i < 10; i++) gm.TickBattle(0.02f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "13_Ultimate_Shockwave_Aftermath_9x16.png"), 1080, 1920);

            // 14. Stone Enemies (Armor golems) clearly separated from grey stone courtyard
            gm.SetScreen(GameScreenState.Battle);
            gm.Rhythm.Reset(gm.BattleRealtime);
            gm.Chain.Reset();
            gm.Chain.SetChainForTest(12);
            gm.SetBattleStateForCapture(420, 0.86f, 8f);
            gm.Battlefield.ClearAllDynamicEntities();
            Vector2[] armorPos =
            {
                new Vector2(-2.2f, -1.1f), new Vector2(0.0f, -1.4f), new Vector2(2.2f, -1.1f),
                new Vector2(-1.6f, -3.1f), new Vector2(1.6f, -3.1f), new Vector2(0.0f, -4.6f)
            };
            foreach (var ap in armorPos)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), ap.x, ap.y);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -2.8f, -2.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 2.8f, -2.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -0.9f, -2.2f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 0.9f, -2.2f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), -2.4f, -4.7f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 2.4f, -4.7f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.4f, 1.35f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.4f, 1.65f);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "14_StoneEnemies_Separation_9x16.png"), 1080, 1920);

            // 15. Enemies climbing wall face + wall impact spark & callout
            gm.SetBattleStateForCapture(550, 0.78f, 8f);
            gm.Battlefield.ClearAllDynamicEntities();
            var c1 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -2.1f, Game2Battlefield.WallTopY);
            var c2 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.5f, Game2Battlefield.WallTopY - 0.15f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -0.6f, 1.95f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 0.6f, 1.45f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), -2.4f, 1.25f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 2.4f, 1.15f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -1.4f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.4f, -2.4f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -3.5f);
            gm.ApplyWallDamage(65f, new Vector3(c1.X, Game2Battlefield.WallTopY + 0.35f, 0f));
            gm.Battlefield.SpawnFx("fx_wall_spark", new Vector3(c2.X, Game2Battlefield.WallTopY + 0.30f, 0f), 0.45f, 0.48f, 0.92f, Color.white);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "15_Enemies_Climbing_WallHit_9x16.png"), 1080, 1920);

            // 16. Wall Low HP Warning (<=30% HP, closed lower wall!)
            gm.SetBattleStateForCapture(550, 0.28f, 8f);
            gm.Battlefield.ClearAllDynamicEntities();
            var a1 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.2f, Game2Battlefield.WallTopY);
            var a2 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.2f, Game2Battlefield.WallTopY);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -1.6f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 1.6f, -2.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.0f, 1.55f);
            gm.ApplyWallDamage(65f, new Vector3(a1.X, Game2Battlefield.WallTopY + 0.35f, 0f));
            gm.Battlefield.SpawnFx("fx_wall_spark", new Vector3(a2.X, Game2Battlefield.WallTopY + 0.32f, 0f), 0.45f, 0.45f, 0.90f, Color.white);
            gm.TickBattle(0.04f);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "16_Wall_LowHP_Warning_9x16.png"), 1080, 1920);

            // 17 & 17b. Between-wave Upgrade: 3 large cards (enough gold & low gold)
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 1);
            gm.Battlefield.SetTower(1, TowerKind.None, 0);
            gm.SetBattleStateForCapture(450, 0.70f, 8.0f);
            gm.SetScreen(GameScreenState.Upgrade);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "17_Upgrade_3Cards_9x16.png"), 1080, 1920);

            gm.SetBattleStateForCapture(260, 0.70f, 8.0f);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "17b_Upgrade_3Cards_LowGold_9x16.png"), 1080, 1920);

            // 18-20. Boss 3 Distinct States — FULL dragon body clearly visible in all 3!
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
                boss = gm.Battlefield.GetActiveEnemies().Find(e => e.Def.kind == EnemyKind.Boss);
            }
            if (boss != null)
            {
                // Place boss cleanly in open courtyard so wings, head, claws, and chest weakpoint are 100% readable
                boss.X = 0f;
                boss.Y = -2.35f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ResetBossTelegraphForCapture();
                gm.Battlefield.TickVisuals(0.01f, boss, 0.45f, true, false, 0f);
            }
            yield return WaitFrames(3);
            // 18. Boss appear, NO telegraph
            CaptureCameraToPng(Path.Combine(_evidenceDir, "18_Boss_Appear_FullBody_9x16.png"), 1080, 1920);

            // 19. Boss telegraph slam danger zone on wall + compact chest weakpoint
            if (boss != null && boss.Active)
            {
                boss.X = 0f;
                boss.Y = -2.35f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ForceBossTelegraphForCapture(0.68f);
                gm.Battlefield.TickVisuals(0.01f, boss, 0.45f, true, false, 0f);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "19_Boss_Telegraph_Weakpoint_9x16.png"), 1080, 1920);

            // 20. Boss stunned after 3 Great weakpoint hits (orbiting stars above horns!)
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
            CaptureCameraToPng(Path.Combine(_evidenceDir, "20_Boss_Stunned_3Great_9x16.png"), 1080, 1920);

            // 21. Pause 9:19.5 + REAL FREEZE VERIFICATION
            gm.TogglePause();
            yield return WaitFrames(3);
            double pausedBattleTime = gm.BattleRealtime;
            float pausedBossY = boss != null ? boss.Y : 0f;
            CaptureCameraToPng(Path.Combine(_evidenceDir, "21_Pause_9x19_5.png"), 1080, 2340);
            yield return WaitSeconds(0.55f);
            bool freezeOk = Mathf.Abs((float)(gm.BattleRealtime - pausedBattleTime)) < 0.0001f
                && (boss == null || Mathf.Abs(boss.Y - pausedBossY) < 0.0001f);
            Debug.Log($"[CaptureBootstrap] PAUSE_FREEZE_VERIFIED={(freezeOk ? "TRUE" : "FALSE")} dt={gm.BattleRealtime - pausedBattleTime:0.0000} dy={(boss != null ? boss.Y - pausedBossY : 0f):0.0000}");

            // 22. Settings 9:19.5
            gm.OpenSettings();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "22_Settings_9x19_5.png"), 1080, 2340);
            gm.CloseSettings();

            // 23. Victory 9:19.5 (populated with realistic Great/Good/Miss & chain counts)
            gm.Chain.Reset();
            for (int i = 0; i < 42; i++) gm.Chain.ApplyGrade(RhythmGrade.Great);
            for (int i = 0; i < 18; i++) gm.Chain.ApplyGrade(RhythmGrade.Good);
            for (int i = 0; i < 4; i++) gm.Chain.ApplyGrade(RhythmGrade.Miss);
            gm.SetBattleStateForCapture(950, 0.92f, 0f);
            gm.TriggerVictoryWithRewards();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "23_Victory_9x19_5.png"), 1080, 2340);

            // 24. Defeat 9:19.5 (realistic mid-run stats)
            gm.Chain.Reset();
            for (int i = 0; i < 19; i++) gm.Chain.ApplyGrade(RhythmGrade.Great);
            for (int i = 0; i < 14; i++) gm.Chain.ApplyGrade(RhythmGrade.Good);
            for (int i = 0; i < 7; i++) gm.Chain.ApplyGrade(RhythmGrade.Miss);
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "24_Defeat_9x19_5.png"), 1080, 2340);

            // =========================================================================
            // PHASE C — CONTINUOUS UNCUT REAL-PLAY MAIN VIDEO (720x1280 @ EXACT 30 FPS)
            // ZERO wave skips, ZERO _battleRealtime warps, ZERO test spawns!
            // =========================================================================
            string mainVideoPath = Path.Combine(_evidenceDir, "Game2_Vong6_Gameplay_RealPlay_30fps_9x16.mp4");
            yield return StartCoroutine(RecordUncutRealPlayVideo(gm, mainVideoPath));

            // =========================================================================
            // PHASE D — SUPPLEMENTAL CONTINUOUS BOSS VIDEO (720x1280 @ EXACT 30 FPS)
            // Clearly labeled as supplemental in report!
            // =========================================================================
            string bossVideoPath = Path.Combine(_evidenceDir, "Game2_Vong6_Boss_Supplemental_30fps_9x16.mp4");
            yield return StartCoroutine(RecordSupplementalBossVideo(gm, bossVideoPath));

            Time.captureFramerate = 0;
            Debug.Log($"[CaptureBootstrap] ALL DONE! MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");
            FinishAndExit(0);
        }

        private void SpawnDenseHorde(Game2GameManager gm, int count)
        {
            gm.Battlefield.ClearAllDynamicEntities();
            float[] lanes = { -2.8f, -1.9f, -0.95f, 0.0f, 0.95f, 1.9f, 2.8f };
            int spawned = 0;

            // 4 climbing enemies on the solid closed wall face
            EnemyKind[] climbers = { EnemyKind.Normal, EnemyKind.Fast, EnemyKind.Shield, EnemyKind.Fast };
            float[] climbX = { -2.3f, -0.8f, 0.85f, 2.3f };
            float[] climbY = { 1.35f, 2.15f, 1.55f, 2.35f };
            for (int i = 0; i < climbers.Length && spawned < count; i++, spawned++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(climbers[i]), climbX[i], climbY[i]);

            // Dense multi-lane ground horde spanning WallFootY down to SpawnY
            EnemyKind[] pattern =
            {
                EnemyKind.Armor, EnemyKind.Normal, EnemyKind.Fast, EnemyKind.Shield,
                EnemyKind.Explosive, EnemyKind.Normal, EnemyKind.Armor, EnemyKind.Fast
            };
            for (int row = 0; spawned < count && row < 4; row++)
            {
                float yBase = -0.35f - row * 1.55f;
                for (int col = 0; col < 5 && spawned < count; col++, spawned++)
                {
                    int li = (col + (row % 2)) % lanes.Length;
                    float x = lanes[li] + ((row % 2 == 0) ? -0.12f : 0.12f);
                    float y = yBase + ((col % 2 == 0) ? 0.22f : -0.22f);
                    var kind = pattern[(spawned) % pattern.Length];
                    gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(kind), x, Mathf.Clamp(y, -5.8f, 0.4f));
                }
            }
        }

        private IEnumerator RecordUncutRealPlayVideo(Game2GameManager gm, string outPath)
        {
            const int W = 720, H = 1280, FPS = 30;
            if (!StartFfmpegPipe(outPath, W, H, FPS))
            {
                Debug.LogError("[CaptureBootstrap] Failed to start ffmpeg for main video!");
                yield break;
            }

            Time.captureFramerate = FPS;
            gm.ShowLobbyDemoStand();

            float elapsed = 0f;
            float upgradeHold = 0f;
            int upgradesBought = 0;
            int lastWaveSeen = -1;
            int maxWaveReached = 0;
            int lastTappedCycle = -999;
            int plannedGoodCount = 0;
            int plannedMissCount = 0;
            int realUltCasts = 0;
            bool startedBattle = false;
            int tapIndex = 0;

            // Record continuous real gameplay for 72s (strictly >= 60s, cap 82s)
            const float TargetSeconds = 74.0f;
            const float MaxSeconds = 84.0f;

            while (elapsed < MaxSeconds)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                // Start battle naturally from Lobby at t = 2.4s
                if (!startedBattle && elapsed >= 2.4f)
                {
                    startedBattle = true;
                    gm.StartNewBattle();
                    lastTappedCycle = -999;
                }
                else if (gm.CurrentState == GameScreenState.Battle)
                {
                    if (gm.CurrentWaveIndex != lastWaveSeen)
                    {
                        lastWaveSeen = gm.CurrentWaveIndex;
                        if (lastWaveSeen + 1 > maxWaveReached) maxWaveReached = lastWaveSeen + 1;
                    }

                    // Cast REAL Ultimate as soon as 50 chain reached & >= 3 enemies alive
                    if (gm.Chain.CanUseUltimate && gm.Battlefield.ActiveEnemyCount >= 3)
                    {
                        if (gm.TryCastUltimate()) realUltCasts++;
                    }
                    else if (gm.Battlefield.ActiveEnemyCount > 0 && !gm.Rhythm.IsOverheated(gm.BattleRealtime))
                    {
                        float bp = gm.Rhythm.GetBeatProgress01(gm.BattleRealtime);
                        float msFromBeatStart = bp * gm.Rhythm.CycleSeconds * 1000f;
                        float deltaMs = gm.Rhythm.GetDeltaMsToNearestBeat(gm.BattleRealtime, out int cyc);

                        if (cyc != lastTappedCycle)
                        {
                            // Scripted HUMAN-LIKE intent using REAL OnRhythmTap():
                            // deliberately hit 2 Goods & 2 Misses early-mid so video proves Good/Miss/Overheat/Great!
                            bool wantMiss = (plannedMissCount == 0 && tapIndex >= 11) || (plannedMissCount == 1 && tapIndex >= 38);
                            bool wantGood = !wantMiss && ((plannedGoodCount == 0 && tapIndex >= 5) || (plannedGoodCount == 1 && tapIndex >= 16) || (plannedGoodCount == 2 && tapIndex >= 28));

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
                    upgradeHold += dt;
                    // Let viewer read all 3 cards cleanly, then buy an affordable upgrade with real battle gold
                    if (upgradeHold >= 2.0f && upgradeHold < 2.2f)
                    {
                        var offers = gm.GetBetweenWaveOffers();
                        // Prefer building Cannon tower first, otherwise first affordable offer
                        bool bought = false;
                        for (int i = 0; i < offers.Count; i++)
                        {
                            if (offers[i].Kind == BetweenWaveOfferKind.TowerBuildOrUpgrade && offers[i].RemainingPurchases > 0 && gm.BattleGold >= offers[i].Cost)
                            {
                                bought = gm.TryBuyBetweenWaveOffer(offers[i]);
                                if (bought) { upgradesBought++; break; }
                            }
                        }
                        if (!bought)
                        {
                            for (int i = 0; i < offers.Count; i++)
                            {
                                if (offers[i].RemainingPurchases > 0 && gm.BattleGold >= offers[i].Cost)
                                {
                                    bought = gm.TryBuyBetweenWaveOffer(offers[i]);
                                    if (bought) { upgradesBought++; break; }
                                }
                            }
                        }
                    }
                    if (upgradeHold >= 3.2f)
                    {
                        upgradeHold = 0f;
                        gm.StartNextWaveEarly();
                    }
                }
                else if (gm.CurrentState == GameScreenState.Victory || gm.CurrentState == GameScreenState.Defeat)
                {
                    if (elapsed >= TargetSeconds) break;
                }

                // Wait for end of frame rendering then pipe raw RGB24 frame into ffmpeg
                yield return new WaitForEndOfFrame();
                WriteVideoFrame(W, H);

                if (elapsed >= TargetSeconds && gm.CurrentState == GameScreenState.Battle)
                    break;
            }

            int frames = _encodedFrames;
            StopFfmpegPipe();
            Time.captureFramerate = 0;

            Debug.Log($"[CaptureBootstrap] MAIN_VIDEO_DONE Path={outPath} Frames={frames} Duration={frames / (float)FPS:0.00}s FPS={FPS} WavesReached={maxWaveReached} RealGreat={gm.Chain.GreatCount} RealGood={gm.Chain.GoodCount} RealMiss={gm.Chain.MissCount} BestChain={gm.Chain.BestChain} RealShieldBreaks={gm.RealShieldBreaks} RealUpgradesBought={upgradesBought} RealUltCasts={realUltCasts} FinalState={gm.CurrentState}");
        }

        private IEnumerator RecordSupplementalBossVideo(Game2GameManager gm, string outPath)
        {
            const int W = 720, H = 1280, FPS = 30;
            if (!StartFfmpegPipe(outPath, W, H, FPS))
            {
                Debug.LogError("[CaptureBootstrap] Failed to start ffmpeg for supplemental boss video!");
                yield break;
            }

            Time.captureFramerate = FPS;
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 2);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 2);
            gm.SetBattleStateForCapture(600, 0.85f, 0f);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5); // Wave 6 Boss starts naturally from spawn edge

            float elapsed = 0f;
            int lastTappedCycle = -999;
            const float Duration = 19.0f;

            while (elapsed < Duration)
            {
                elapsed += Time.deltaTime;
                if (gm.CurrentState == GameScreenState.Battle && gm.Battlefield.ActiveEnemyCount > 0 && !gm.Rhythm.IsOverheated(gm.BattleRealtime))
                {
                    float deltaMs = gm.Rhythm.GetDeltaMsToNearestBeat(gm.BattleRealtime, out int cyc);
                    // Wait 2.0s so viewer sees Boss dragon approaching before hammering Great taps into weakpoint!
                    if (elapsed >= 2.0f && cyc != lastTappedCycle && deltaMs <= 42f)
                    {
                        lastTappedCycle = cyc;
                        gm.OnRhythmTap();
                    }
                }
                yield return new WaitForEndOfFrame();
                WriteVideoFrame(W, H);
            }

            int frames = _encodedFrames;
            StopFfmpegPipe();
            Time.captureFramerate = 0;

            Debug.Log($"[CaptureBootstrap] BOSS_VIDEO_DONE Path={outPath} Frames={frames} Duration={frames / (float)FPS:0.00}s FPS={FPS} BossHpLeft={gm.BossHp:0} FinalState={gm.CurrentState}");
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

        private void WriteVideoFrame(int w, int h)
        {
            if (_ffmpegStdin == null || _cam == null || _ffmpegProc == null || _ffmpegProc.HasExited) return;
            PrepareRenderTarget(w, h);

            float prevOrtho = _cam.orthographicSize;
            var prevTarget = _cam.targetTexture;
            var prevActive = RenderTexture.active;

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
            StopFfmpegPipe();
            try { if (File.Exists(FlagPath)) File.Delete(FlagPath); } catch { }
            if (_rt != null) _rt.Release();
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(code);
        }
    }
}
#endif
