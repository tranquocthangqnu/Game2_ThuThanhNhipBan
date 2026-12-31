using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Game2.Core;
using Game2.Gameplay;

namespace Game2.EditorTools
{
    public static class Game2ConfigValidator
    {
        [MenuItem("Game2/Validate Config (10x12)")]
        public static void ValidateFromMenu()
        {
            var cfg = GameConfigData.CreateDefault();
            var catalog = AssetDatabase.LoadAssetAtPath<Game2SpriteCatalog>(Game2SceneBuilder.CatalogPath);
            var errors = Validate(cfg, catalog);
            if (errors.Count == 0)
                Debug.Log("[ConfigValidator] PASSED: 10 chapters × 12 stages (120 stages), unique IDs, valid BPM/gold/enemies/towers/cards/sprites.");
            else
                Debug.LogError($"[ConfigValidator] FAILED ({errors.Count} errors):\n- " + string.Join("\n- ", errors));
        }

        public static List<string> Validate(GameConfigData cfg, Game2SpriteCatalog catalog = null)
        {
            var errors = ConfigValidator.Validate(cfg);
            if (catalog != null)
            {
                string[] required = { "hero_idle", "tower_cannon", "tower_ice", "tower_lightning", "enemy_normal", "boss_dragon", "fx_great", "fx_good", "fx_miss", "fx_ice", "fx_lightning" };
                foreach (var k in required)
                {
                    if (catalog.Get(k) == null)
                        errors.Add($"SpriteCatalog missing required key: {k}");
                }
            }
            return errors;
        }
    }
}
