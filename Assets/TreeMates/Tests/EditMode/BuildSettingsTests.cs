using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace TreeMates
{
    public sealed class BuildSettingsTests
    {
        [Test]
        public void AndroidPlayerUsesPlaytestSettings()
        {
            Assert.That(PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android),
                Is.EqualTo("com.treemates.treemate"));
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android),
                Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures,
                Is.EqualTo(AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7));
        }

        [Test]
        public void FirstEnabledBuildSceneIsBootstrap()
        {
            var first = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);
            Assert.That(first, Is.Not.Null);
            Assert.That(first.path, Is.EqualTo("Assets/TreeMates/Scenes/Bootstrap.unity"));
        }

        [TestCase("Master.strings")]
        [TestCase("Master")]
        [TestCase("Voice")]
        [TestCase("Music")]
        [TestCase("Ambience")]
        public void AndroidFmodSourceBankExists(string bank)
        {
            var path = Path.Combine("FMOD", "TreeMates", "Build", "Mobile", bank + ".bank");
            Assert.That(File.Exists(path), Is.True, $"Missing Mobile FMOD bank: {path}");
            Assert.That(new FileInfo(path).Length, Is.Positive, $"Empty Mobile FMOD bank: {path}");
        }
    }
}
