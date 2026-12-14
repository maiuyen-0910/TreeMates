using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TreeMates
{
    public static class BuildAndroid
    {
        /// <summary>Builds a debug-signed APK for playtesting.</summary>
        [MenuItem("TreeMates/Build/Android APK (thử)")]
        public static void BuildTestApk()
        {
            try
            {
                PrepareTarget();
                // Đo dữ liệu chơi cần mạng: ép bật quyền INTERNET.
                PlayerSettings.Android.forceInternetPermission = true;

                var scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray();
                if (scenes.Length == 0 || Path.GetFileNameWithoutExtension(scenes[0]) != "Bootstrap")
                {
                    throw new BuildFailedException("Bootstrap must be the first enabled build scene.");
                }

                FmodSetup.ConfigureBanks(BuildTarget.Android);
                var output = Path.GetFullPath("Builds/Android/TreeMate-" + PlayerSettings.bundleVersion + ".apk");
                Directory.CreateDirectory(Path.GetDirectoryName(output));

                var report = BuildApk(scenes, output);
                if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
                {
                    throw new BuildFailedException(
                        $"APK build returned {report.summary.result} ({report.summary.totalErrors} errors).");
                }

                var apk = new FileInfo(output);
                Debug.Log($"Android APK: {apk.FullName} ({apk.Length:N0} bytes)");
            }
            catch (Exception exception)
            {
                Debug.LogError($"Android APK build failed: {exception}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void PrepareTarget()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                throw new BuildFailedException("Install Android Build Support for this Unity Editor.");
            }

            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                return;
            }

            // Unity must select the target before importing the project in batch mode.
            if (Application.isBatchMode)
            {
                throw new BuildFailedException("Restart the batch build with -buildTarget Android.");
            }

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                throw new BuildFailedException("Could not switch the active build target to Android.");
            }
        }

        private static BuildReport BuildApk(string[] scenes, string output)
        {
            var appBundle = EditorUserBuildSettings.buildAppBundle;
            var exportProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var development = EditorUserBuildSettings.development;
            var customKeystore = PlayerSettings.Android.useCustomKeystore;
            var splitApks = PlayerSettings.Android.buildApkPerCpuArchitecture;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.development = false;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                return BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = appBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = exportProject;
                EditorUserBuildSettings.development = development;
                PlayerSettings.Android.useCustomKeystore = customKeystore;
                PlayerSettings.Android.buildApkPerCpuArchitecture = splitApks;
            }
        }
    }
}
