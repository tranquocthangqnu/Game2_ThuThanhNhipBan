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

            // Pre-render a tiny hidden quad behind the camera with key shaders/sprites to compile PSOs
            if (cam != null && catalog != null)
            {
                var tempRoot = new GameObject("_WarmupScratch");
                tempRoot.transform.position = cam.transform.position + cam.transform.forward * 2.0f;
                string[] keys = { "fx_bullet", "fx_explosion", "fx_lightning", "fx_ice", "fx_great", "tower_ice", "tower_lightning", "enemy_normal" };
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
                cam.Render();
                Object.Destroy(tempRoot);
            }

            if (audio != null)
            {
                audio.EnsureReady();
            }

            Canvas.ForceUpdateCanvases();
            sw.Stop();
            LastWarmupMs = (float)sw.Elapsed.TotalMilliseconds;
            IsWarmedUp = true;
            Debug.Log($"[WarmupService] Warm-up completed in {LastWarmupMs:0.00}ms");
        }
    }
}
