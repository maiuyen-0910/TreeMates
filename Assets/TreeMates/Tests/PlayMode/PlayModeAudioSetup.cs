using NUnit.Framework;

namespace TreeMates
{
    [SetUpFixture]
    public sealed class PlayModeAudioSetup
    {
        [OneTimeSetUp]
        public void UseFakeAudio()
        {
            GameAudio.EnsureInitialized().SetBackend(new FakeAudioBackend());
        }

        [OneTimeTearDown]
        public void RestoreDefaultAudio()
        {
            GameAudio.Instance?.SetBackend(null);
        }
    }
}
