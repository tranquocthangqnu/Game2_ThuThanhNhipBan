using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game2.EditorTools
{
    public static class Game2AndroidBuilder
    {
        public const string OutputApkPath = "Builds/Game2_ThuThanhNhipBan_AutoTest_Release.apk";

        [MenuItem("Game2/4. Build Android Release APK")]
        public static void BuildReleaseApk()
        {
            Game2AssetSetup.ImportTmpEssentials();
            Game2SceneBuilder.BuildAll();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[Game2AndroidBuilder] Failed to switch active build target to Android.");
                    EditorApplication.Exit(2);
                    return;
                }
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;

            var androidTarget = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(androidTarget, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.bundleVersion = "0.8.0";
            PlayerSettings.Android.bundleVersionCode = 8;

            string fullPath = Path.GetFullPath(OutputApkPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            if (File.Exists(fullPath)) File.Delete(fullPath);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Game2SceneBuilder.ScenePath },
                locationPathName = fullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            DateTime start = DateTime.UtcNow;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            TimeSpan elapsed = DateTime.UtcNow - start;

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Game2AndroidBuilder] BUILD FAILED: {report.summary.result} Errors={report.summary.totalErrors} Warnings={report.summary.totalWarnings} Time={elapsed.TotalSeconds:0.0}s");
                EditorApplication.Exit(1);
                return;
            }

            var fi = new FileInfo(fullPath);
            double mb = fi.Exists ? fi.Length / (1024.0 * 1024.0) : 0.0;
            Debug.Log($"[Game2AndroidBuilder] BUILD SUCCEEDED Path={fullPath} Bytes={fi.Length} SizeMB={mb:0.00} Package={PlayerSettings.GetApplicationIdentifier(androidTarget)} Version={PlayerSettings.bundleVersion} (code {PlayerSettings.Android.bundleVersionCode}) Arch=ARM64 Backend=IL2CPP Dev=false Time={elapsed.TotalSeconds:0.0}s");
        }
    }
}
