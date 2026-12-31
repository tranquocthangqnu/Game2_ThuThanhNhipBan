using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game2.EditorTools
{
    public static class Game2EvidenceCapturer
    {
        private static string FlagPath => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "RUN_CAPTURE.flag");

        [MenuItem("Game2/3. Capture 16 Screenshots + Video Frames")]
        public static void RunEvidenceCapture()
        {
            Game2AssetSetup.ImportTmpEssentials();
            Game2SceneBuilder.BuildAll();
            EditorSceneManager.OpenScene(Game2SceneBuilder.ScenePath);

            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "Logs"));
            File.WriteAllText(FlagPath, "1");

            EditorApplication.isPlaying = true;
        }
    }
}
