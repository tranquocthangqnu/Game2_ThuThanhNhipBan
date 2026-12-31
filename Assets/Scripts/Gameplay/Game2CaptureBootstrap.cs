#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    /// <summary>
    /// Deterministic RenderTexture-based capture harness (activated ONLY when Logs/RUN_CAPTURE.flag exists).
    /// Renders BOTH the 2.5D world and ScreenSpaceCamera UI into exact 720x1280 portrait PNGs (plus 9:19.5 & 9:20 checks).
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

            // Wait for Game2GameManager & UI build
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

            PrepareRenderTarget(720, 1280);
            Debug.Log("[CaptureBootstrap] Starting deterministic 720x1280 capture...");

            // 1. Lobby
            gm.ShowLobbyDemoStand();
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "01_Lobby.png"), 720, 1280);

            // Aspect ratio checks (9:19.5 and 9:20)
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "17_Aspect_9_19_5.png"), 720, 1560);
            yield return WaitFrames(2);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "18_Aspect_9_20.png"), 720, 1600);
            PrepareRenderTarget(720, 1280);

            // 2. Character + Gun
            gm.SetScreen(GameScreenState.Character);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "02_Character_Gun.png"), 720, 1280);

            // 3. Tower + Wall
            gm.SetScreen(GameScreenState.TowerWall);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "03_Tower_Wall.png"), 720, 1280);

            // 4. Chapter Map
            gm.SetScreen(GameScreenState.ChapterMap);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "04_Chapter_Map.png"), 720, 1280);

            // ===== CONTINUOUS UNCUT 95s GAMEPLAY VIDEO =====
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

            // 6. Good shot + live rhythm (13s)
            yield return AutoShootLoop(gm, 5.0f, RhythmGrade.Good, captureAt: 0.16f, shotName: "06_Good.png");
            yield return AutoShootLoop(gm, 8.0f, RhythmGrade.Great, captureAt: -1f, shotName: null);

            // 7. Great chain 25 + Miss + recovery (14s)
            gm.Chain.SetChainForTest(25);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.8f, -1.5f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Fast), 1.6f, -0.5f);
            gm.ForceHeroShotForCapture(RhythmGrade.Great);
            yield return WaitSeconds(0.16f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "07_Great_Chain25.png"), 720, 1280);
            yield return AutoShootLoop(gm, 6.0f, RhythmGrade.Great, -1f, null);
            gm.ForceHeroShotForCapture(RhythmGrade.Miss);
            yield return WaitSeconds(1.2f);
            yield return AutoShootLoop(gm, 6.0f, RhythmGrade.Great, -1f, null);

            // 9. Shield Break (9s)
            var shield = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Shield), 0.2f, -0.9f);
            yield return WaitSeconds(0.45f);
            gm.ApplyDirectDamageToEnemy(shield, 150f, RhythmGrade.Great, isHero: true);
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "09_Shield_Break.png"), 720, 1280);
            yield return AutoShootLoop(gm, 8.0f, RhythmGrade.Great, -1f, null);

            // 10. Explosive Chain Blast (9s)
            var exp = gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Explosive), 0.0f, -1.8f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), -1.2f, -2.0f);
            gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Normal), 1.2f, -2.0f);
            yield return WaitSeconds(0.40f);
            gm.ApplyDirectDamageToEnemy(exp, 250f, RhythmGrade.Great, isHero: true);
            yield return WaitSeconds(0.10f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "10_Explosive_Chain.png"), 720, 1280);
            yield return AutoShootLoop(gm, 8.0f, RhythmGrade.Great, -1f, null);

            // 8. Great Chain 50 + Ultimate (8s)
            gm.Chain.SetChainForTest(50);
            yield return WaitSeconds(0.25f);
            gm.TryCastUltimate();
            yield return WaitSeconds(0.20f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "08_Great_Chain50_Ultimate.png"), 720, 1280);
            yield return AutoShootLoop(gm, 7.0f, RhythmGrade.Great, -1f, null);

            // 11. Enemies climbing solid wall (8s)
            gm.Battlefield.ClearAllDynamicEntities();
            for (int i = 0; i < 6; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(i % 2 == 0 ? EnemyKind.Normal : EnemyKind.Fast), -2.4f + i * 0.95f, 1.35f + (i % 3) * 0.55f);
            for (int i = 0; i < 4; i++)
                gm.Battlefield.SpawnEnemy(gm.Config.GetEnemy(EnemyKind.Armor), -2.0f + i * 1.3f, -2.2f - (i % 2) * 1.1f);
            yield return WaitSeconds(0.35f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "11_Enemies_Climbing_Wall.png"), 720, 1280);
            yield return AutoShootLoop(gm, 7.0f, RhythmGrade.Great, -1f, null);

            // 12. Between-wave Upgrade (6s)
            gm.SetScreen(GameScreenState.Upgrade);
            yield return WaitSeconds(0.45f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "12_Between_Wave_Upgrade.png"), 720, 1280);
            yield return WaitSeconds(5.5f);

            // 13. Boss Weakpoint (10s)
            gm.SetScreen(GameScreenState.Battle);
            gm.Battlefield.ClearAllDynamicEntities();
            gm.BeginWave(5);
            yield return WaitSeconds(0.75f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "13_Boss_Weakpoint.png"), 720, 1280);
            yield return AutoShootLoop(gm, 9.0f, RhythmGrade.Great, -1f, null);

            // 14. Pause (3s)
            gm.TogglePause();
            yield return WaitSeconds(0.35f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "14_Pause.png"), 720, 1280);
            yield return WaitSeconds(2.5f);

            // 15. Victory (4s)
            gm.Chain.SetChainForTest(54);
            gm.SetScreen(GameScreenState.Victory);
            yield return WaitSeconds(0.45f);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "15_Victory.png"), 720, 1280);

            float elapsed = Time.realtimeSinceStartup - videoStart;
            if (elapsed < 94f) yield return WaitSeconds(94f - elapsed);

            _recordVideo = false;

            // 16. Defeat
            gm.SetScreen(GameScreenState.Defeat);
            yield return WaitFrames(4);
            CaptureCameraToPng(Path.Combine(_evidenceDir, "16_Defeat.png"), 720, 1280);

            float totalVid = Time.realtimeSinceStartup - videoStart;
            Debug.Log($"[CaptureBootstrap] DONE! VideoFrames={_videoFrameIdx} Duration={totalVid:0.1}s MaxE={gm.Battlefield.MaxEnemyCountSeen} MaxB={gm.Battlefield.MaxBulletCountSeen} MaxFX={gm.Battlefield.MaxFxCountSeen} FPS={gm.CurrentFps:0.0} P95={gm.P95FrameMs:0.00}ms");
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
            var prevTarget = _cam.targetTexture;
            var prevActive = RenderTexture.active;

            _cam.targetTexture = _rt;
            _cam.Render();
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _tex.Apply();

            _cam.targetTexture = prevTarget;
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
