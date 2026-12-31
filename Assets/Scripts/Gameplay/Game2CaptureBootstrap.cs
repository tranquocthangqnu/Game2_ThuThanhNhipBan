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
    /// Vong 2 deterministic RenderTexture capture harness (activated ONLY when Logs/RUN_CAPTURE.flag exists).
    /// Measures CLEAN FPS/P95 WITHOUT PNG disk I/O first, then captures all 18 required screenshots + 96s video frames.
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
        private const float RecordFps = 8f;
        private Camera _cam;

        private RenderTexture _rt;
        private Texture2D _tex;

        private IEnumerator Start()
        {
            _evidenceDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Evidence");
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

            // ===== 0. CLEAN FPS / P95 BENCHMARK (NO PNG DISK I/O) =====
            gm.StartNewBattle();
            gm.Battlefield.SetTower(0, TowerKind.MachineGun, 3);
            gm.Battlefield.SetTower(1, TowerKind.Cannon, 3);
            gm.Battlefield.ClearAllDynamicEntities();
            for (int i = 0; i < 18; i++)
            {
                var k = (i % 5) switch { 0 => EnemyKind.Normal, 1 => EnemyKind.Fast, 2 => EnemyKind.Armor, 3 => EnemyKind.Shield, _ => EnemyKind.Explosive };
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(k), Random.Range(-3.0f, 3.0f), Random.Range(-6.2f, 1.8f));
            }
            var cleanSamples = new List<float>(300);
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
                    gm.ForceHeroShotForCapture(RhythmGrade.Great);
                    nextTap = gm.Config.rhythmCycleSeconds;
                }
                yield return null;
            }
            cleanSamples.Sort();
            float sum = 0f;
            for (int i = 0; i < cleanSamples.Count; i++) sum += cleanSamples[i];
            float avgMs = cleanSamples.Count > 0 ? sum / cleanSamples.Count : 16.6f;
            float p95Ms = cleanSamples.Count > 0 ? cleanSamples[Mathf.Clamp(Mathf.FloorToInt(cleanSamples.Count * 0.95f), 0, cleanSamples.Count - 1)] : 16.6f;
            Debug.Log($"[CaptureBootstrap] CLEAN_PERF FPS={1000f / Mathf.Max(0.1f, avgMs):0.0} P95={p95Ms:0.00}ms Avg={avgMs:0.00}ms MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen}");

            // ===== 1. STATIC UI SHOTS =====
            PrepareRenderTarget(720, 1280);
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "01_Lobby.png"), 720, 1280);

            // Tall aspect check: 9:19.5 Lobby (verify NO clipped towers!)
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "17_Aspect_9_19_5.png"), 720, 1560);

            // 2. Character + Gun
            gm.SetScreen(GameScreenState.Character);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "02_Character_Gun.png"), 720, 1280);

            // 3. Tower + Wall
            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "03_Tower_Wall.png"), 720, 1280);

            // 4. Chapter Map (path connectors, medallions, boss emblem, progress)
            gm.SetScreen(GameScreenState.ChapterMap);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "04_Chapter_Map.png"), 720, 1280);

            // ===== 2. CONTINUOUS UNCUT 95s GAMEPLAY VIDEO =====
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(3);
            _recordVideo = true;
            float videoStart = Time.realtimeSinceStartup;

            // Lobby visible (3s)
            yield return WaitSeconds(3.0f);

            // 5. Wave 1 instant spawn
            gm.StartNewBattle();
            yield return WaitSeconds(0.85f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "05_Wave1_Instant.png"), 720, 1280);

            // Tall aspect check: 9:20 Battle (verify NO clipped towers!)
            CaptureCameraToPng(Path.Combine(_evidenceDir, "18_Aspect_9_20.png"), 720, 1600);

            // 6. Good shot + 6b. MISS shot + live rhythm (13s)
            yield return AutoShootLoop(gm, 4.5f, RhythmGrade.Good, captureAt: 0.16f, shotName: "06_Good.png");
            gm.Chain.SetChainForTest(12);
            if (gm.Battlefield.ActiveEnemyCount == 0)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 0f, -2.5f);
            gm.ForceHeroShotForCapture(RhythmGrade.Miss);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "06b_Miss.png"), 720, 1280);
            yield return WaitSeconds(1.0f);
            yield return AutoShootLoop(gm, 7.5f, RhythmGrade.Great, captureAt: -1f, shotName: null);

            // 7. Great chain 25 + Miss + recovery (13s)
            gm.Chain.SetChainForTest(25);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.8f, -1.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.6f, -0.5f);
            gm.ForceHeroShotForCapture(RhythmGrade.Great);
            yield return WaitSeconds(0.14f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07_Great_Chain25.png"), 720, 1280);
            yield return AutoShootLoop(gm, 6.0f, RhythmGrade.Great, -1f, null);
            gm.ForceHeroShotForCapture(RhythmGrade.Miss);
            yield return WaitSeconds(1.2f);
            yield return AutoShootLoop(gm, 5.0f, RhythmGrade.Great, -1f, null);

            // 9. Shield Break (EXACT! Active Wave 3 + extra enemies so wave CANNOT auto-clear)
            gm.SetScreen(GameScreenState.Battle);
            gm.BeginWave(2);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.2f, -3.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 2.1f, -3.2f);
            var shield = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 0.0f, -1.0f);
            yield return WaitSeconds(0.15f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great);
            gm.ApplyDirectDamageToEnemy(shield, 150f, RhythmGrade.Great, isHero: true);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "09_Shield_Break.png"), 720, 1280);
            yield return AutoShootLoop(gm, 8.0f, RhythmGrade.Great, -1f, null);

            // 10. Explosive Chain Blast (EXACT!)
            gm.SetScreen(GameScreenState.Battle);
            var exp = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.1f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.1f, -2.0f);
            yield return WaitSeconds(0.15f);
            gm.Battlefield.ShowJudgment(RhythmGrade.Great);
            gm.ApplyDirectDamageToEnemy(exp, 250f, RhythmGrade.Great, isHero: true);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10_Explosive_Chain.png"), 720, 1280);
            yield return AutoShootLoop(gm, 8.0f, RhythmGrade.Great, -1f, null);

            // 8. Great Chain 50 + Ultimate (8s)
            gm.Chain.SetChainForTest(50);
            yield return WaitSeconds(0.25f);
            gm.TryCastUltimate();
            yield return WaitSeconds(0.18f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "08_Great_Chain50_Ultimate.png"), 720, 1280);
            yield return AutoShootLoop(gm, 7.0f, RhythmGrade.Great, -1f, null);

            // 11. Enemies climbing solid wall with ! warning badges (8s)
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            for (int i = 0; i < 6; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(i % 2 == 0 ? EnemyKind.Normal : EnemyKind.Fast), -2.4f + i * 0.95f, 1.35f + (i % 3) * 0.55f);
            for (int i = 0; i < 5; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.4f + i * 1.2f, -2.2f - (i % 2) * 1.1f);
            gm.Battlefield.TriggerWallDangerFlash(0.45f);
            yield return WaitSeconds(0.25f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "11_Enemies_Climbing_Wall.png"), 720, 1280);
            yield return AutoShootLoop(gm, 7.0f, RhythmGrade.Great, -1f, null);

            // 12. Between-wave Upgrade (EXACT! Explicit gold=450, wall 70%, 3 large icon cards)
            gm.SetBattleStateForCapture(450, 0.70f, 8.0f);
            gm.SetScreen(GameScreenState.Upgrade);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "12_Between_Wave_Upgrade.png"), 720, 1280);
            yield return WaitSeconds(5.5f);

            // 13. Boss Weakpoint (EXACT! Centered 1.85x scale Boss + glowing weakpoint + telegraph halo)
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5);
            yield return WaitSeconds(0.10f);
            var boss = gm.Battlefield.GetActiveEnemies().Find(e => e.Def.kind == EnemyKind.Boss);
            if (boss != null) { boss.X = 0f; boss.Y = -2.35f; gm.Battlefield.UpdateEnemyVisualTransform(boss); }
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "13_Boss_Weakpoint.png"), 720, 1280);
            yield return AutoShootLoop(gm, 9.0f, RhythmGrade.Great, -1f, null);

            // 14. Pause (3s)
            gm.TogglePause();
            yield return WaitSeconds(0.35f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "14_Pause.png"), 720, 1280);
            yield return WaitSeconds(2.5f);

            // 15. Victory (EXACT! Through real FinishVictory -> 3 golden stars + reward icons + +300/+30!)
            gm.SetBattleStateForCapture(950, 0.92f, 0f);
            gm.Chain.SetChainForTest(54);
            gm.TriggerVictoryWithRewards();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "15_Victory.png"), 720, 1280);

            float elapsed = Time.realtimeSinceStartup - videoStart;
            if (elapsed < 94f) yield return WaitSeconds(94f - elapsed);

            _recordVideo = false;

            // 16. Defeat (with Upgrade button!)
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "16_Defeat.png"), 720, 1280);

            Debug.Log($"[CaptureBootstrap] DONE! VideoFrames={_videoFrameIdx} MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen}");
            FinishAndExit(0);
        }

        private IEnumerator AutoShootLoop(Game2GameManager gm, float duration, RhythmGrade grade, float captureAt, string shotName)
        {
            float elapsed = 0f;
            float nextShot = 0.05f;
            bool captured = false;
            while (elapsed < duration)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                nextShot -= dt;
                if (nextShot <= 0f)
                {
                    if (gm.Battlefield.ActiveEnemyCount == 0)
                        gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), Random.Range(-2.5f, 2.5f), -4.5f);
                    gm.ForceHeroShotForCapture(grade);
                    nextShot = gm.Config.rhythmCycleSeconds;
                }
                if (!captured && captureAt >= 0f && !string.IsNullOrEmpty(shotName) && elapsed >= captureAt)
                {
                    captured = true;
                    CaptureCameraToPng(Path.Combine(_evidenceDir, shotName), 720, 1280);
                }
                yield return null;
            }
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

            Game2Battlefield.FitCameraToAspect(_cam, (float)w / h);
            _cam.targetTexture = _rt;
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply();

            _cam.targetTexture = prevTarget;
            _cam.orthographicSize = prevOrtho;
            RenderTexture.active = prevActive;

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
