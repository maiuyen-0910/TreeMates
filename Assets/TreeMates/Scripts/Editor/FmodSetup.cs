using System.Collections.Generic;
using System.IO;
using FMODUnity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TreeMates
{
    public sealed class FmodSetup : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        private const string Source = "FMOD/TreeMates/Build";
        private const string BankFolder = "TreeMatesFMOD";
        private static readonly string[] Banks = { "Master.strings", "Master", "Voice", "Music", "Ambience" };

        public int callbackOrder => 10;

        /// <summary>Configures FMOD, stages the active target's banks and saves scene listeners.</summary>
        [MenuItem("TreeMates/Configure FMOD")]
        public static void Configure()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            var target = EditorUserBuildSettings.activeBuildTarget;
            ConfigureBanks(target);
            EventManager.RefreshBanks();

            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var entry in EditorBuildSettings.scenes)
                {
                    if (!entry.enabled)
                    {
                        continue;
                    }
                    var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                    if (AddListener(scene))
                    {
                        EditorSceneManager.SaveScene(scene);
                    }
                }
            }
            finally
            {
                if (previous.Length > 0 && !string.IsNullOrEmpty(previous[0].path))
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                }
            }
        }

        /// <inheritdoc/>
        public void OnPreprocessBuild(BuildReport report) => ConfigureBanks(report.summary.platform);

        /// <inheritdoc/>
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null)
            {
                AddListener(scene);
            }
        }

        internal static void ConfigureBanks(BuildTarget target)
        {
            var directory = BuildDirectory(target);
            foreach (var name in Banks)
            {
                var path = Path.Combine(Source, directory, name + ".bank");
                if (!File.Exists(path))
                {
                    throw new BuildFailedException("Missing FMOD bank: " + path);
                }
            }

            var settings = Settings.Instance;
            settings.HasSourceProject = true;
            settings.SourceProjectPath = "FMOD/TreeMates/TreeMates.fspro";
            settings.HasPlatforms = true;
            settings.SourceBankPath = Source;
            settings.ImportType = ImportType.StreamingAssets;
            settings.TargetSubFolder = BankFolder;
            settings.BankLoadType = BankLoadType.Specified;
            settings.MasterBanks = new List<string> { "Master" };
            settings.Banks = new List<string> { "Voice", "Music", "Ambience" };
            settings.BanksToLoad = new List<string>(Banks);
            EditorUtility.SetDirty(settings);

            var editorSettings = FMODUnity.EditorSettings.Instance;
            SetBankDirectory(editorSettings.GetPlatform(target), directory);
            var activeTarget = EditorUserBuildSettings.activeBuildTarget;
            if (activeTarget != target)
            {
                SetBankDirectory(editorSettings.GetPlatform(activeTarget), BuildDirectory(activeTarget));
            }
            SetBankDirectory(settings.PlayInEditorPlatform, "Desktop");
            AssetDatabase.SaveAssets();

            var destination = Path.Combine(Application.streamingAssetsPath, BankFolder);
            Directory.CreateDirectory(destination);
            foreach (var name in Banks)
            {
                var file = name + ".bank";
                var source = Path.Combine(Source, directory, file);
                var output = Path.Combine(destination, file);
                if (!File.Exists(output) || File.GetLastWriteTimeUtc(source) != File.GetLastWriteTimeUtc(output) ||
                    new FileInfo(source).Length != new FileInfo(output).Length)
                {
                    File.Copy(source, output, true);
                    File.SetLastWriteTimeUtc(output, File.GetLastWriteTimeUtc(source));
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static string BuildDirectory(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.Android:
                case BuildTarget.iOS:
                    return "Mobile";
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                case BuildTarget.StandaloneOSX:
                case BuildTarget.StandaloneLinux64:
                    return "Desktop";
                default:
                    throw new BuildFailedException("Tree Mate FMOD bank target is unsupported: " + target);
            }
        }

        private static void SetBankDirectory(Platform platform, string directory)
        {
            var properties = new SerializedObject(platform);
            properties.FindProperty("active").boolValue = true;
            properties.FindProperty("Properties.BuildDirectory.HasValue").boolValue = true;
            properties.FindProperty("Properties.BuildDirectory.Value").stringValue = directory;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool AddListener(Scene scene)
        {
            GameObject host = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<StudioListener>(true))
                {
                    return false;
                }
                var camera = root.GetComponentInChildren<Camera>();
                if (camera && camera.CompareTag("MainCamera"))
                {
                    host = camera.gameObject;
                }
                if (scene.name == GameSession.SplashScene && root.GetComponent<Bootstrap>())
                {
                    host = root;
                }
            }
            if (!host)
            {
                return false;
            }

            host.AddComponent<StudioListener>();
            return true;
        }
    }
}
