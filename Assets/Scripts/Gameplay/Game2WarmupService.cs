using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game2.Gameplay
{
    /// <summary>
    /// Pre-warms sprite shaders, pooled VFX materials, UI canvases, and audio clips
    /// before revealing the Lobby so Wave 1 has zero first-frame shader/PSO spikes.
    /// </summary>
    public static class Game2WarmupService
    {
        public static float LastWarmupMs { get; private set; }
        public static bool IsWarmedUp { get; private set; }

        public static void WarmupAll(Camera cam, Game2SpriteCatalog catalog, ProceduralAudioService audio)
        {
            var sw = Stopwatch.StartNew();

            if (catalog != null && catalog.sprites != null)
            {
                // Ensure sprite lookup dictionary is built
                _ = catalog.Get("hero_idle");
                _ = catalog.Get("fx_explosion");
                _ = catalog.Get("fx_lightning");
                _ = catalog.Get("fx_ice");
                _ = catalog.Get("tower_ice");
                _ = catalog.Get("tower_lightning");
            }

            // Pre-render a tiny hidden quad behind the camera with key shaders/sprites + TMP Vietnamese glyphs to compile PSOs
            if (cam != null && catalog != null)
            {
                var tempRoot = new GameObject("_WarmupScratch");
                tempRoot.transform.position = cam.transform.position + cam.transform.forward * 2.0f;
                string[] keys = {
                    "fx_bullet", "fx_explosion", "fx_lightning", "fx_ice", "fx_great", "fx_good", "fx_miss",
                    "tower_ice", "tower_lightning", "tower_cannon",
                    "enemy_normal", "enemy_fast", "enemy_armor", "enemy_shield", "enemy_explosive",
                    "enemy_elite", "enemy_breaker", "enemy_flying", "enemy_healer", "boss_dragon"
                };
                for (int i = 0; i < keys.Length; i++)
                {
                    var sp = catalog.Get(keys[i]);
                    if (sp == null) continue;
                    var go = new GameObject($"W_{i}");
                    go.transform.SetParent(tempRoot.transform, false);
                    go.transform.localScale = Vector3.one * 0.001f;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.color = new Color(1f, 1f, 1f, 0.01f);
                }

                var tmpGo = new GameObject("W_TMP");
                tmpGo.transform.SetParent(tempRoot.transform, false);
                tmpGo.transform.localScale = Vector3.one * 0.001f;
                var tmp = tmpGo.AddComponent<TMPro.TextMeshPro>();
                VietnameseFontHelper.ApplyTo(tmp);
                tmp.text = "ĐỢT THÀNH BĂNG SÉT ❄⚡★●✕ GIÁP TƠ BOM THỦ LĨNH 0123456789";
                tmp.outlineWidth = 0.28f;
                tmp.color = new Color(1f, 1f, 1f, 0.01f);

                cam.Render();
                Object.Destroy(tempRoot);
            }

            if (audio != null)
            {
                audio.EnsureReady();
            }

            Canvas.ForceUpdateCanvases();
            System.GC.Collect();
            sw.Stop();
            LastWarmupMs = (float)sw.Elapsed.TotalMilliseconds;
            IsWarmedUp = true;
            Debug.Log($"[WarmupService] Warm-up completed in {LastWarmupMs:0.00}ms");
        }
    }
}
