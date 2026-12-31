#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    /// <summary>
    /// Vong 5 deterministic evidence harness (activated ONLY when Logs/RUN_CAPTURE.flag exists).
    /// Measures CLEAN FPS/P95/Particles WITHOUT PNG disk I/O, verifies true Pause freeze,
    /// captures all 26 required PNGs into Docs/Evidence/Vong5/, and records 12fps uncut video frames.
    /// </summary>
    public class Game2CaptureBootstrap : MonoBehaviour
    {
        private static string FlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_CAPTURE.flag");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckAndAttach()
        {
            if (!File.Exists(FlagPath)) return;
            var go = new GameObject("Game2CaptureBootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<Game2CaptureBootstrap>();
        }

        private string _evidenceDir;
        private string _videoDir;
        private int _videoFrameIdx;
        private bool _recordVideo;
        private float _videoAccum;
        private const float RecordFps = 12f;
        private Camera _cam;

        private RenderTexture _rt;
        private Texture2D _tex;

        private IEnumerator Start()
        {
            _evidenceDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence", "Vong5");
            _videoDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "VideoFrames");
            Directory.CreateDirectory(_evidenceDir);
            if (Directory.Exists(_videoDir)) Directory.Delete(_videoDir, true);
            Directory.CreateDirectory(_videoDir);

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

            // ===== 0. CLEAN FPS / P95 / PARTICLE BENCHMARK (NO PNG DISK I/O) =====
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 3);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 3);
            gm.Battlefield.ClearAllDynamicEntities();
            for (int i = 0; i < 20; i++)
            {
                var k = (i % 5) switch
                {
                    0 => EnemyKind.Normal,
                    1 => EnemyKind.Fast,
                    2 => EnemyKind.Armor,
                    3 => EnemyKind.Shield,
                    _ => EnemyKind.Explosive
                };
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(k), Random.Range(-3.0f, 3.0f), Random.Range(-6.2f, 1.8f));
            }
            var cleanSamples = new List<float>(360);
            float benchT = 0f;
            float nextTap = 0.25f;
            while (benchT < 4.0f)
            {
                float dt = Time.unscaledDeltaTime;
                benchT += dt;
                nextTap -= dt;
                if (dt > 0f && dt < 0.5f) cleanSamples.Add(dt * 1000f);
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
            Debug.Log($"[CaptureBootstrap] CLEAN_PERF FPS={1000f / Mathf.Max(0.1f, avgMs):0.0} P95={p95Ms:0.00}ms Avg={avgMs:0.00}ms MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");

            // ===== 1. STATIC LOBBY & SUBMENU SHOTS =====
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "01_Lobby_9x16.png"), 1080, 1920);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "02_Lobby_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "03_Lobby_9x20.png"), 1080, 2400);

            gm.SetScreen(GameScreenState.Character);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "04_Character_Gun_9x16.png"), 1080, 1920);

            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "05_Tower_Wall_9x16.png"), 1080, 1920);

            gm.SetScreen(GameScreenState.ChapterMap);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "06_Chapter_Map_9x16.png"), 1080, 1920);

            // ===== 2. CONTINUOUS UNCUT GAMEPLAY VIDEO + ALL BATTLE EVIDENCE =====
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(3);
            _recordVideo = true;

            yield return WaitSeconds(1.8f);

            // Wave 1 instant spawn + rhythm ring visible
            gm.StartNewBattle();
            yield return WaitSeconds(0.55f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07_Gameplay_Wave1_Rhythm_9x16.png"), 1080, 1920);

            // Same exact gameplay state with BOTH towers built across all 3 aspect ratios!
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 2);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 2);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07b_Gameplay_BothTowers_9x16.png"), 1080, 1920);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "08_Gameplay_BothTowers_9x19_5.png"), 1080, 2340);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "09_Gameplay_BothTowers_9x20.png"), 1080, 2400);

            // Deterministic GOOD (+140ms through real RhythmJudge)
            gm.Chain.SetChainForTest(6);
            var gRes = gm.TriggerDeterministicTap(RhythmGrade.Good);
            Debug.Log($"[CaptureBootstrap] DET_GOOD accepted={gRes.Accepted} grade={gRes.Grade} deltaMs={gRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.14f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10_Good_Damage_Chain_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.6f);

            // Deterministic GREAT (+20ms through real RhythmJudge)
            gm.Chain.SetChainForTest(24);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.6f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.6f, -1.2f);
            var grRes = gm.TriggerDeterministicTap(RhythmGrade.Great);
            Debug.Log($"[CaptureBootstrap] DET_GREAT accepted={grRes.Accepted} grade={grRes.Grade} deltaMs={grRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain}");
            yield return WaitSeconds(0.14f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "11_Great_Damage_Chain_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.6f);

            // Deterministic MISS (+260ms -> -3 chain + 0.4s OVERHEAT!)
            gm.Chain.SetChainForTest(15);
            if (gm.Battlefield.ActiveEnemyCount == 0)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0f, -2.2f);
            var mRes = gm.TriggerDeterministicTap(RhythmGrade.Miss);
            Debug.Log($"[CaptureBootstrap] DET_MISS accepted={mRes.Accepted} grade={mRes.Grade} deltaMs={mRes.DeltaMs:0.0} chain={gm.Chain.CurrentChain} overheat={gm.Rhythm.IsOverheated(gm.BattleRealtime)}");
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "12_Miss_Overheat_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.5f);

            // Shield Break by GREAT (clean non-overlapping VỠ KHIÊN! above GREAT)
            gm.SetScreen(GameScreenState.Battle);
            gm.BeginWave(2);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -3.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 2.1f, -3.2f);
            var shield = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 0.0f, -1.2f);
            yield return WaitSeconds(0.12f);
            // Brief blocked feedback on armor/video then break shield with Great
            gm.ApplyDirectDamageToEnemy(shield, 100f, RhythmGrade.Good, isHero: true);
            yield return WaitSeconds(0.45f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(shield, 150f, RhythmGrade.Great, isHero: true);
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "13_Shield_Break_Great_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.4f);

            // Explosive Chain Reaction (multi-layer blast + fiery arcs to neighbors!)
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            var exp = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.1f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.1f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 0.0f, -3.0f);
            yield return WaitSeconds(0.10f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great, 2);
            gm.ApplyDirectDamageToEnemy(exp, 250f, RhythmGrade.Great, isHero: true);
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "14_Explosive_Chain_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.6f);

            // Ultimate Multi-Layer Sequence (capture right at Phase 2 core + double shockwaves + sparks + beams!)
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -1.8f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 1.8f, -1.6f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -0.9f, -2.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.9f, -2.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0.0f, -0.8f);
            gm.Chain.SetChainForTest(50);
            yield return WaitSeconds(0.10f);
            gm.TryCastUltimate();
            yield return WaitSeconds(0.13f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "15_Ultimate_MultiLayer_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.6f);

            // Climbing enemies separated cleanly from wall face
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.SetBattleStateForCapture(550, 0.85f, 8f);
            for (int i = 0; i < 5; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(i % 2 == 0 ? EnemyKind.Normal : EnemyKind.Fast), -2.2f + i * 1.1f, 1.30f + (i % 3) * 0.55f);
            for (int i = 0; i < 4; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.1f + i * 1.4f, -2.5f - (i % 2) * 1.1f);
            yield return WaitSeconds(0.25f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "16_Enemies_Climbing_Wall_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.1f);

            // Enemies hitting wall top + Low HP (30%) crimson Wall HP warning badge
            gm.SetBattleStateForCapture(550, 0.30f, 8f);
            gm.Battlefield.ClearAllDynamicEntities();
            var attacker1 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.2f, Game2Battlefield.WallTopY);
            var attacker2 = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.3f, Game2Battlefield.WallTopY);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), 0.0f, -1.8f);
            gm.ApplyWallDamage(65f, new Vector3(attacker1.X, Game2Battlefield.WallTopY + 0.35f, 0f));
            gm.Battlefield.SpawnFx("fx_wall_spark", new Vector3(attacker2.X, Game2Battlefield.WallTopY + 0.35f, 0f), 0.45f, 0.45f, 0.90f, Color.white);
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "17_Wall_Hit_LowHP_Warning_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.2f);

            // Between-wave Upgrade: STRICTLY 3 large cards (Hero + Tower + Wall) — Enough gold (450)
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 1);
            gm.Battlefield.SetTower(1, TowerKind.None, 0);
            gm.SetBattleStateForCapture(450, 0.70f, 8.0f);
            gm.SetScreen(GameScreenState.Upgrade);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "18_Upgrade_3Cards_EnoughGold_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.6f);

            // Between-wave Upgrade: Low gold (260) -> 2 cards dimmed unaffordable + 1 bright affordable (Wall 250V)
            gm.SetBattleStateForCapture(260, 0.70f, 8.0f);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "19_Upgrade_3Cards_LowGold_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.2f);

            // Boss Telegraph + Chest Weakpoint + Separated Boss HP bar
            gm.SetBattleStateForCapture(600, 0.75f, 0f);
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5);
            EnemyUnit boss = null;
            float waitBossT = 0f;
            while (boss == null && waitBossT < 2.0f)
            {
                yield return null;
                waitBossT += Time.unscaledDeltaTime;
                boss = gm.Battlefield.GetActiveEnemies().Find(e => e.Def.kind == EnemyKind.Boss);
            }
            if (boss != null)
            {
                boss.X = 0f;
                boss.Y = -0.85f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ForceBossTelegraphForCapture(0.68f);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "20_Boss_Telegraph_Weakpoint_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.4f);

            // Boss Stunned after 3 Great weakpoint hits
            if (boss != null && boss.Active)
            {
                boss.X = 0f;
                boss.Y = -0.85f;
                gm.Battlefield.UpdateEnemyVisualTransform(boss);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
                gm.ApplyDirectDamageToEnemy(boss, 100f, RhythmGrade.Great, isHero: true);
            }
            yield return WaitFrames(3);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "21_Boss_Stunned_3Great_9x16.png"), 1080, 1920);
            yield return WaitSeconds(1.4f);

            // Pause Modal at 9:19.5 + REAL FREEZE VERIFICATION!
            gm.TogglePause();
            yield return WaitFrames(3);
            double pausedBattleTime = gm.BattleRealtime;
            float pausedBossY = boss != null ? boss.Y : 0f;
            CaptureCameraToPng(Path.Combine(_evidenceDir, "22_Pause_9x19_5.png"), 1080, 2340);
            yield return WaitSeconds(0.6f);
            bool freezeOk = Mathf.Abs((float)(gm.BattleRealtime - pausedBattleTime)) < 0.0001f
                && (boss == null || Mathf.Abs(boss.Y - pausedBossY) < 0.0001f);
            Debug.Log($"[CaptureBootstrap] PAUSE_FREEZE_VERIFIED={(freezeOk ? "TRUE" : "FALSE")} dt={gm.BattleRealtime - pausedBattleTime:0.0000} dy={(boss != null ? boss.Y - pausedBossY : 0f):0.0000}");

            // Stop continuous video after Pause check
            _recordVideo = false;

            // Settings Modal at 9:19.5
            gm.OpenSettings();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "23_Settings_9x19_5.png"), 1080, 2340);
            gm.CloseSettings();
            yield return WaitFrames(2);

            // Victory Modal at 9:19.5
            gm.SetBattleStateForCapture(950, 0.92f, 0f);
            gm.Chain.SetChainForTest(54);
            gm.TriggerVictoryWithRewards();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "24_Victory_9x19_5.png"), 1080, 2340);

            // Defeat Modal at 9:19.5
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "25_Defeat_9x19_5.png"), 1080, 2340);

            Debug.Log($"[CaptureBootstrap] DONE! VideoFrames={_videoFrameIdx} MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} MaxP={gm.Battlefield.MaxParticleCountSeen}");
            FinishAndExit(0);
        }

        private void LateUpdate()
        {
            if (!_recordVideo || _cam == null) return;
            _videoAccum += Time.unscaledDeltaTime;
            if (_videoAccum >= 1f / RecordFps)
            {
                _videoAccum = 0f;
                string p = Path.Combine(_videoDir, $"frame_{_videoFrameIdx:0000}.png");
                _videoFrameIdx++;
                CaptureCameraToPng(p, 720, 1280);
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
            try { if (File.Exists(FlagPath)) File.Delete(FlagPath); } catch { }
            if (_rt != null) _rt.Release();
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(code);
        }
    }
}
#endif
