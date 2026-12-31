using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game2.EditorTools
{
    public static class Game2DotARunner
    {
        private static string FlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A.flag");

        [MenuItem("Game2/4. Run Đợt A Balance, Perf, Shots & Video")]
        public static void RunDotA()
        {
            Game2AssetSetup.ConfigureAll();
            Game2SceneBuilder.BuildAll();
            Game2ConfigValidator.ValidateFromMenu();
            EditorSceneManager.OpenScene(Game2SceneBuilder.ScenePath);

            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "Logs"));
            File.WriteAllText(FlagPath, "1");
            EditorApplication.isPlaying = true;
        }

        private static string VideoOnlyFlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_DOT_A_VIDEO_ONLY.flag");

        [MenuItem("Game2/6. Record Đợt A 30fps Video Only")]
        public static void RunVideoOnly()
        {
            EditorSceneManager.OpenScene(Game2SceneBuilder.ScenePath);
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "Logs"));
            File.WriteAllText(VideoOnlyFlagPath, "1");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Game2/5. Rebuild Clean Lobby Scene")]
        public static void RebuildClean()
        {
            if (File.Exists(FlagPath)) File.Delete(FlagPath);
            Game2AssetSetup.ConfigureAll();
            Game2SceneBuilder.BuildAll();
            Game2ConfigValidator.ValidateFromMenu();
        }
    }
}
