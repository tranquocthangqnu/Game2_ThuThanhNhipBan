using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Game2.Gameplay;

namespace Game2.EditorTools
{
    public static class Game2SceneBuilder
    {
        public const string CatalogPath = "Assets/Resources/Game2SpriteCatalog.asset";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Game2/2. Build Sprite Catalog & Main Scene")]
        public static void BuildAll()
        {
            var catalog = BuildSpriteCatalog();
            BuildMainScene(catalog);
            Debug.Log("[Game2SceneBuilder] Built Game2SpriteCatalog and Assets/Scenes/Main.unity.");
        }

        public static Game2SpriteCatalog BuildSpriteCatalog()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            var catalog = AssetDatabase.LoadAssetAtPath<Game2SpriteCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<Game2SpriteCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.sprites.Clear();
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/Sprites" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                {
                    catalog.sprites.Add(new NamedSprite
                    {
                        key = Path.GetFileNameWithoutExtension(path),
                        sprite = sp
                    });
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Game2SceneBuilder] Indexed {catalog.sprites.Count} sprites into catalog.");
            return catalog;
        }

        private static void BuildMainScene(Game2SpriteCatalog catalog)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera (Orthographic 2.5D portrait stage)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.28f, 0.56f, 0.88f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();

            // EventSystem (Input System package compatible)
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            // Game Manager & Battlefield
            var root = new GameObject("Game2Root");
            var gm = root.AddComponent<Game2GameManager>();
            var bf = root.AddComponent<Game2Battlefield>();
            var audio = root.AddComponent<ProceduralAudioService>();
            gm.SpriteCatalog = catalog;
            gm.MainCamera = cam;
            gm.Battlefield = bf;
            gm.Audio = audio;

            // UI Canvas Controller
            var canvasGo = new GameObject("Game2Canvas");
            var ui = canvasGo.AddComponent<Game2UIController>();
            ui.GM = gm;
            ui.Catalog = catalog;

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Register scene in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
        }
    }
}
