using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Game2.EditorTools
{
    public static class Game2DotA2Runner
    {
        private static string FullFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A2.flag");
        private static string SimOnlyFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A2_SIM_ONLY.flag");

        [MenuItem("Game2/A2. Sim & Perf Only")]
        public static void RunSimAndPerfOnly()
        {
            ClearFlags();
            Game2AssetSetup.ConfigureAll();
            Game2SceneBuilder.BuildAll();
            Game2ConfigValidator.ValidateFromMenu();
            EditorSceneManager.OpenScene(Game2SceneBuilder.ScenePath);
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "Logs"));
            File.WriteAllText(SimOnlyFlagPath, "1");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Game2/A2. Full Capture, Video & Balance")]
        public static void RunDotA2()
        {
            ClearFlags();
            Game2AssetSetup.ConfigureAll();
            Game2SceneBuilder.BuildAll();
            Game2ConfigValidator.ValidateFromMenu();
            EditorSceneManager.OpenScene(Game2SceneBuilder.ScenePath);
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "Logs"));
            File.WriteAllText(FullFlagPath, "1");
            EditorApplication.isPlaying = true;
        }

        public static void ClearFlags()
        {
            if (File.Exists(FullFlagPath)) File.Delete(FullFlagPath);
            if (File.Exists(SimOnlyFlagPath)) File.Delete(SimOnlyFlagPath);
        }
    }
}
