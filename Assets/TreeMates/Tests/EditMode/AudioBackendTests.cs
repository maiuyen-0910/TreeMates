using System.Text.RegularExpressions;
using FMODUnity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TreeMates
{
    public sealed class AudioBackendTests
    {
        [Test]
        public void MissingBanksWarnOnceAndDoNotInitializeAnAudioDevice()
        {
            var settings = Settings.Instance;
            var original = settings.SourceBankPath;
            settings.SourceBankPath = "FMOD/__TreeMatesMissingBanksForTest__";
            try
            {
                using (var audio = new FmodAudioBackend())
                {
                    LogAssert.Expect(LogType.Warning, new Regex(@"^\[TreeMates\]\[FMOD\] Audio unavailable: Missing FMOD bank:"));
                    Assert.DoesNotThrow(() =>
                    {
                        audio.PlayOneShot("event:/UI/U_tap");
                        audio.StartLoop("event:/Music/M1_Menu");
                        audio.SetSnapshot("snapshot:/Pause", true);
                        audio.SetVca("Music", .5f);
                        audio.SetPaused(true);
                        audio.StopIntro();
                    });
                    LogAssert.NoUnexpectedReceived();
                }
            }
            finally
            {
                settings.SourceBankPath = original;
            }
        }
    }
}
