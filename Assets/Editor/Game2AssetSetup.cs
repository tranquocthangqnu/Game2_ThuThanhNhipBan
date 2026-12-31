using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Game2.Core;

namespace Game2.EditorTools
{
    public static class Game2AssetSetup
    {
        private const string SpritesRoot = "Assets/Art/Sprites";
        private const string AtlasRoot = "Assets/Art/Atlases";

        [MenuItem("Game2/0. Import TMP Essential Resources")]
        public static void ImportTmpEssentials()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                Debug.Log("[Game2AssetSetup] TMP Settings already present.");
                return;
            }
            string cacheDir = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            if (Directory.Exists(cacheDir))
            {
                foreach (var dir in Directory.GetDirectories(cacheDir, "com.unity.ugui@*"))
                {
                    string pkg = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                    if (File.Exists(pkg))
                    {
                        AssetDatabase.ImportPackage(pkg, false);
                        AssetDatabase.Refresh();
                        Debug.Log($"[Game2AssetSetup] Imported TMP Essential Resources from {pkg}");
                        return;
                    }
                }
            }
            Debug.LogWarning("[Game2AssetSetup] TMP Essential Resources.unitypackage not found in PackageCache.");
        }

        [MenuItem("Game2/1. Configure Sprites & Build Atlases")]
        public static void ConfigureAll()
        {
            ImportTmpEssentials();
            EnsureFolder("Assets/Resources/Config");
            EnsureFolder(AtlasRoot);

            // Export default JSON config
            var cfg = GameConfigData.CreateDefault();
            File.WriteAllText("Assets/Resources/Config/game2_config.json", JsonUtility.ToJson(cfg, true));

            AssetDatabase.Refresh();

            ConfigureFolder("Assets/Art/Sprites/UI", new Vector2(0.5f, 0.5f), 100f);
            ConfigureFolder("Assets/Art/Sprites/FX", new Vector2(0.5f, 0.5f), 100f);
            ConfigureFolder("Assets/Art/Sprites/Background", new Vector2(0.5f, 0.5f), 100f);
            ConfigureFolder("Assets/Art/Sprites/Enemies", new Vector2(0.5f, 0.08f), 100f);
            ConfigureFolder("Assets/Art/Sprites/Animation", new Vector2(0.5f, 0.08f), 100f);
            ConfigureCharactersFolder();

            CreateOrUpdateAtlas("UIAtlas", new[] { "Assets/Art/Sprites/UI" }, androidAstc: true);
            CreateOrUpdateAtlas("GameplayAtlas", new[] {
                "Assets/Art/Sprites/Characters",
                "Assets/Art/Sprites/Enemies",
                "Assets/Art/Sprites/Animation",
                "Assets/Art/Sprites/Background"
            }, androidAstc: true);
            CreateOrUpdateAtlas("FXAtlas", new[] { "Assets/Art/Sprites/FX" }, androidAstc: true);

            // Android portrait PlayerSettings
            PlayerSettings.companyName = "Game2Studio";
            PlayerSettings.productName = "Thủ Thành Nhịp Bắn";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.game2.thuthanhnhipban");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Game2AssetSetup] Sprites, Atlases, Config JSON, and Android Portrait settings configured.");
        }

        private static void ConfigureCharactersFolder()
        {
            string folder = "Assets/Art/Sprites/Characters";
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                Vector2 pivot = new Vector2(0.5f, 0.08f);
                if (name == "gun_main" || name == "ground_tile") pivot = new Vector2(0.5f, 0.5f);
                else if (name.StartsWith("tower_machine") || name.StartsWith("tower_cannon") || name == "tower_ice" || name == "tower_lightning") pivot = new Vector2(0.5f, 0.15f);
                else if (name.StartsWith("wall_")) pivot = new Vector2(0.5f, 0.0f);
                ApplySpriteImport(path, pivot, 100f);
            }
        }

        private static void ConfigureFolder(string folder, Vector2 pivot, float ppu)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ApplySpriteImport(path, pivot, ppu);
            }
        }

        private static void ApplySpriteImport(string path, Vector2 pivot, float ppu)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void CreateOrUpdateAtlas(string atlasName, string[] folders, bool androidAstc = true)
        {
            string path = $"{AtlasRoot}/{atlasName}.spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, path);
            }

            var packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            atlas.SetPackingSettings(packing);

            var tex = atlas.GetTextureSettings();
            tex.generateMipMaps = false;
            tex.filterMode = FilterMode.Bilinear;
            atlas.SetTextureSettings(tex);

            if (androidAstc)
            {
                var androidSettings = atlas.GetPlatformSettings("Android");
                androidSettings.name = "Android";
                androidSettings.overridden = true;
                androidSettings.maxTextureSize = 2048;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                androidSettings.compressionQuality = 50;
                atlas.SetPlatformSettings(androidSettings);
            }

            var oldPackables = atlas.GetPackables();
            if (oldPackables != null && oldPackables.Length > 0)
                atlas.Remove(oldPackables);

            var objs = new Object[folders.Length];
            for (int i = 0; i < folders.Length; i++)
                objs[i] = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folders[i]);
            atlas.Add(objs);
            EditorUtility.SetDirty(atlas);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
