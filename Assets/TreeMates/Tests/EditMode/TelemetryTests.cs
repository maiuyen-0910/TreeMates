using NUnit.Framework;

namespace TreeMates
{
    public sealed class TelemetryTests
    {
        [Test]
        public void SettingsAssetExistsAndIsOffUntilEndpointIsSet()
        {
            var settings = TelemetrySettings.Current;
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.token, Is.Not.Empty);
            if (string.IsNullOrWhiteSpace(settings.endpointUrl))
            {
                Assert.That(Telemetry.Configured, Is.False);
                Assert.That(Telemetry.NeedsConsent, Is.False);
                Assert.That(Telemetry.Active, Is.False);
            }
        }

        [TestCase(5)]
        [TestCase(6)]
        [TestCase(11)]
        public void BoosterMilestonesPersistOnEarlierBoards(int milestone)
        {
            var p = new PlayerProgress();
            var board = UnityEngine.ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                board.chapterIndex = 1;
                board.levelIndex = milestone - 1;
                board.levelId = $"c1-l{board.levelIndex:00}";
                Assert.IsFalse(p.BoosterUnlocked(board, milestone));
                p.RecordVictory(board, 3, false);
                board.levelIndex = 1;
                Assert.IsTrue(p.BoosterUnlocked(board, milestone));
                board.levelIndex = milestone;
                Assert.IsTrue(new PlayerProgress().BoosterUnlocked(board, milestone));
            }
            finally { UnityEngine.Object.DestroyImmediate(board); }
        }

        [Test]
        public void ConsentIsAskedOnceAndDefaultsToUnknown()
        {
            Assert.That(new PlayerProgress().settings.dataConsent, Is.Zero);
        }

        [Test]
        public void AgeBandsMapToLabels()
        {
            Assert.That(new PlayerProgress().settings.ageBand, Is.Zero);
            Assert.That(Telemetry.AgeLabel(0), Is.Empty);
            Assert.That(Telemetry.AgeLabel(1), Is.EqualTo("<10"));
            Assert.That(Telemetry.AgeLabel(3), Is.EqualTo("13-17"));
            Assert.That(Telemetry.AgeLabel(6), Is.EqualTo("35+"));
            Assert.That(Telemetry.AgeLabel(7), Is.EqualTo("skip"));
            Assert.That(Telemetry.AgeLabel(8), Is.Empty);
        }

        [Test]
        public void ProfileSurveyIsOptionalOncePerResetAndSurvivesReload()
        {
            var p = new PlayerProgress();
            var answers = new[] { 4, 2, 1, 3, 0 };
            Telemetry.CompleteSurvey(p, answers);
            Assert.IsFalse(p.settings.surveyComplete);
            p.settings.dataConsent = 1;
            Telemetry.CompleteSurvey(p, answers);
            p = PlayerProgress.FromJson(p.ToJson());
            Assert.IsTrue(p.settings.surveyComplete);
            Telemetry.CompleteSurvey(p, new int[5]);
            Assert.AreEqual(4, p.settings.ageBand);
            Assert.AreEqual(2, p.settings.genderBand);
            Assert.AreEqual("survey=1|experience=1|frequency=3|prior=4", Telemetry.SurveyInfo(p.settings));
            p.ResetAll();
            Assert.IsFalse(p.settings.surveyComplete);
            Assert.AreEqual(0, p.settings.dataConsent);
            p.settings.dataConsent = 1;
            Telemetry.CompleteSurvey(p, new int[5]);
            Assert.AreEqual("skip", Telemetry.AgeLabel(p.settings.ageBand));
            Assert.AreEqual("skip", Telemetry.GenderLabel(p.settings.genderBand));
        }

        [Test]
        public void LevelsAreLockedInOrderByDefault()
        {
            Assert.That(DevSettings.UnlockAllLevels, Is.False);
        }
    }
}
