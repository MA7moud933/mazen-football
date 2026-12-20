using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MazenFootball.Editor
{
    /// <summary>One-click Android project settings for Mazen football.</summary>
    public static class ProjectSetup
    {
        [MenuItem("Mazen football/Apply Android Settings")]
        public static void ApplyAndroidSettings()
        {
            PlayerSettings.companyName = "Mazen football";
            PlayerSettings.productName = "Mazen football";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mazenfootball.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("Mazen football: Android settings applied (IL2CPP, ARM64, landscape, API 24-34).");
        }

        [MenuItem("Mazen football/Build Android APK (Development)")]
        public static void BuildAndroidApk()
        {
            ApplyAndroidSettings();
            string path = EditorUtility.SaveFilePanel("Build Mazen football APK", "", "MazenFootball.apk", "apk");
            if (string.IsNullOrEmpty(path)) return;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            BuildPipeline.BuildPlayer(options);
        }

        /// <summary>
        /// Headless Android build for CI (GitHub Actions / GameCI), where no
        /// save-file dialog exists. Output path comes from the
        /// MAZEN_APK_PATH environment variable, defaulting to
        /// build/Android/MazenFootball.apk relative to the project root.
        /// Throws on failure so the CI job reports the real result.
        /// </summary>
        public static void BuildAndroidApkCI()
        {
            ApplyAndroidSettings();
            string path = Environment.GetEnvironmentVariable("MAZEN_APK_PATH");
            if (string.IsNullOrEmpty(path))
                path = Path.Combine("build", "Android", "MazenFootball.apk");
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception(
                    $"Mazen football CI build failed: {report.summary.result} " +
                    $"({report.summary.totalErrors} errors).");
            Debug.Log($"Mazen football: CI APK built at {path} " +
                      $"({report.summary.totalSize} bytes).");
        }
    }
}
