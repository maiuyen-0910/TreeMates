using NUnit.Framework;
using UnityEngine;

namespace TreeMates
{
    public sealed class PlayerProgressTests
    {
        private bool previousUnlock;
        private PlayerProgress progress;
        private LevelDefinition level;

        [SetUp]
        public void CreateProfile()
        {
            previousUnlock = DevSettings.Current.unlockAllLevels;
            DevSettings.Current.unlockAllLevels = false;
            progress = new PlayerProgress();
            level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.levelId = "progress-test";
        }

        [TearDown]
        public void DestroyLevel()
        {
            DevSettings.Current.unlockAllLevels = previousUnlock;
            Object.DestroyImmediate(level);
        }

        [Test]
        public void PreviousCampaignTransfersInventoryWithoutReusingBoardsOrStars()
        {
            var board = Resources.Load<LevelCatalog>("GameCatalog").levels[0];
            progress.RecordVictory(board, 3, false);
            progress.unlockedJournalPages.Add(2);
            progress.MarkSeen("TreeMates.Onboarding.Lesson.c1-l01");
            progress.seeds = 45;
            progress.hints = 2;
            progress.extraMoves = 1;
            progress.settings.dataConsent = 2;
            progress.settings.musicVolume = .35f;
            var manager = new GameManager();
            manager.LoadLevel(board);
            progress.Checkpoint(manager.Current);
            Assert.IsTrue(progress.TryGetUnfinished(out _));

            var original = progress.ToJson();
            var campaign = PlayerProgress.FromPreviousCampaign(original);
            Assert.That(campaign.seeds, Is.EqualTo(45));
            Assert.That(campaign.hints, Is.EqualTo(2));
            Assert.That(campaign.extraMoves, Is.EqualTo(1));
            Assert.That(campaign.settings.dataConsent, Is.EqualTo(2));
            Assert.That(campaign.settings.musicVolume, Is.EqualTo(.35f));
            Assert.That(campaign.BestStars(board.levelId), Is.Zero);
            Assert.IsFalse(campaign.TryGetUnfinished(out _));
            Assert.IsEmpty(campaign.unlockedJournalPages);
            Assert.IsEmpty(campaign.seenOnboarding);
            Assert.That(PlayerProgress.FromJson(original).BestStars(board.levelId), Is.EqualTo(3));
        }

        [Test]
        public void PlaytestAccessUnlocksEveryCampaignEntryWithoutChangingProgress()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var original = progress.ToJson();
            using (var service = new LevelProgressService(catalog, null, progress))
            {
                DevSettings.Current.unlockAllLevels = true;
                for (var index = 0; index < catalog.levels.Length; index++)
                {
                    Assert.That(service.IsUnlocked(index), Is.True, catalog.levels[index].levelId);
                }

                foreach (var chapter in catalog.chapters)
                {
                    Assert.That(service.IsChapterUnlocked(chapter.index), Is.True);
                }

                Assert.That(service.IsChapterUnlockedByProgress(5), Is.False);
                Assert.That(service.IsUnlocked(-1), Is.False);
                Assert.That(service.IsChapterUnlocked(6), Is.False);

                DevSettings.Current.unlockAllLevels = false;
                Assert.That(service.IsUnlocked(0), Is.True);
                Assert.That(service.IsUnlocked(99), Is.False);
                Assert.That(service.IsChapterUnlocked(5), Is.False);
            }
            Assert.That(progress.ToJson(), Is.EqualTo(original));
        }

        [Test]
        public void OnlyHigherStarsEarnSeedsAndCleanWinsCountOncePerLevel()
        {
            Assert.That(progress.RecordVictory(level, 1, true), Is.EqualTo(10));
            Assert.That(progress.WinsWithoutHint, Is.Zero);
            Assert.That(progress.RecordVictory(level, 3, false), Is.EqualTo(20));
            Assert.That(progress.RecordVictory(level, 2, false), Is.Zero);
            Assert.That(progress.BestStars(level.levelId), Is.EqualTo(3));
            Assert.That(progress.seeds, Is.EqualTo(30));
            Assert.That(progress.WinsWithoutHint, Is.EqualTo(1));
        }

        [TestCase(LevelKind.Bonus, 60, 0)]
        [TestCase(LevelKind.Challenge, 110, 1)]
        public void SpecialRewardIsGrantedOnce(LevelKind kind, int firstReward, int items)
        {
            level.kind = kind;
            Assert.That(progress.RecordVictory(level, 1, false), Is.EqualTo(firstReward));
            Assert.That(progress.RecordVictory(level, 3, false), Is.EqualTo(20));
            Assert.That(progress.RecordVictory(level, 3, false), Is.Zero);
            Assert.That(progress.seeds, Is.EqualTo(firstReward + 20));
            Assert.That(progress.hints, Is.EqualTo(items));
            Assert.That(progress.extraMoves, Is.EqualTo(items));
        }

        [Test]
        public void EachHelpSpendsInventoryBeforeSeedsAndDeclinesWhenUnaffordable()
        {
            progress.seeds = 51;
            progress.hints = 1;
            progress.extraMoves = 1;
            Assert.That(progress.SpendHint(), Is.EqualTo(HelpResult.Applied));
            Assert.That(progress.SpendExtraMoves(), Is.EqualTo(HelpResult.Applied));
            Assert.That(progress.hints, Is.Zero);
            Assert.That(progress.extraMoves, Is.Zero);
            Assert.That(progress.seeds, Is.EqualTo(51));

            Assert.That(progress.SpendHint(), Is.EqualTo(HelpResult.Applied));
            Assert.That(progress.seeds, Is.EqualTo(21));
            Assert.That(progress.SpendExtraMoves(), Is.EqualTo(HelpResult.Applied));
            Assert.That(progress.SpendHint(), Is.EqualTo(HelpResult.NotEnoughSeeds));
            Assert.That(progress.SpendExtraMoves(), Is.EqualTo(HelpResult.NotEnoughSeeds));
            Assert.That(progress.seeds, Is.EqualTo(1));
        }

        [Test]
        public void ChapterUnlockRequiresLevel12AndLevelsUseTheirOwnPredecessor()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            var chapterTwo = ScriptableObject.CreateInstance<LevelDefinition>();
            var second = ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                level.chapterIndex = 1;
                level.levelIndex = 11;
                chapterTwo.chapterIndex = 2;
                chapterTwo.levelIndex = 1;
                chapterTwo.levelId = "chapter-two";
                second.chapterIndex = 2;
                second.levelIndex = 2;
                second.levelId = "chapter-two-second";
                catalog.levels = new[] { second, chapterTwo, level };
                using (var service = new LevelProgressService(catalog, null, progress))
                {
                    progress.RecordVictory(level, 1, false);
                    Assert.That(service.IsChapterUnlocked(2), Is.False);
                    Assert.That(service.IsUnlocked(1), Is.False);
                    Assert.That(service.IsUnlocked(0), Is.False);

                    level.levelIndex = 12;
                    level.levelId = "chapter-one-final";
                    progress.RecordVictory(level, 1, false);
                    Assert.That(service.IsChapterUnlocked(2), Is.True);
                    Assert.That(service.IsUnlocked(1), Is.True);
                    Assert.That(service.IsUnlocked(0), Is.False);
                    progress.RecordVictory(chapterTwo, 1, false);
                    Assert.That(service.IsUnlocked(0), Is.True);
                }
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(chapterTwo);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void JsonRoundTripAndResetCoverProfileAndUnfinishedBoard()
        {
            level.chapterIndex = 2;
            level.levelIndex = 12;
            level.kind = LevelKind.Challenge;
            progress.RecordVictory(level, 2, false);
            CollectionAssert.AreEqual(new[] { 2 }, progress.unlockedJournalPages);
            Assert.That(progress.appearances[(int)PlantColor.Orange].model, Is.EqualTo(2));
            progress.appearances[(int)PlantColor.Red].effect = 1;
            progress.readJournalPages.Add(2);
            progress.MarkSeen("tutorial");
            progress.MarkSeen("dialogue");
            progress.MarkSeen("need");
            progress.settings.musicVolume = .3f;
            progress.settings.effectsVolume = .4f;
            progress.settings.plantVoice = false;
            progress.settings.vibration = true;
            progress.settings.colorShapes = false;

            var demo = Resources.Load<LevelCatalog>("DemoCatalog").levels[0];
            var game = new GameManager { Progress = progress };
            game.LoadLevel(demo);
            Assert.That(game.UseHint(), Is.EqualTo(HelpResult.Applied));
            Assert.That(game.UseExtraMoves(), Is.EqualTo(HelpResult.Applied));

            var json = progress.ToJson();
            var copy = PlayerProgress.FromJson(json);
            Assert.That(copy.version, Is.EqualTo(1));
            Assert.That(copy.ToJson(), Is.EqualTo(json));
            Assert.That(copy.TryGetUnfinished(out var snapshot), Is.True);
            Assert.That(snapshot.bonusUsed && snapshot.hintUsed, Is.True);

            copy.ResetAll();
            Assert.That(copy.TryGetUnfinished(out _), Is.False);
            Assert.That(copy.ToJson(), Is.EqualTo(new PlayerProgress().ToJson()));
        }

        [Test]
        public void ProfileWithMasterVolumeKeepsEveryAudioSetting()
        {
            const string legacyJson = "{\"version\":1,\"seeds\":17,\"settings\":{" +
                "\"masterVolume\":0.5,\"musicVolume\":0.3,\"effectsVolume\":0.4," +
                "\"plantVoice\":false,\"vibration\":true,\"colorShapes\":false}}";

            var copy = PlayerProgress.FromJson(legacyJson);

            Assert.That(copy.seeds, Is.EqualTo(17));
            Assert.That(copy.settings.musicVolume, Is.EqualTo(.3f));
            Assert.That(copy.settings.effectsVolume, Is.EqualTo(.4f));
            Assert.That(copy.settings.plantVoice, Is.False);
            Assert.That(copy.settings.vibration, Is.True);
            Assert.That(copy.settings.colorShapes, Is.False);
            // Âm lượng tổng (thêm lại 09/12/2026) được giữ nguyên khi đọc hồ sơ cũ.
            Assert.That(copy.settings.masterVolume, Is.EqualTo(.5f));
        }

        [Test]
        public void PaidActionsCheckpointAndDefeatCanResumeOnlyAfterBuyingMoves()
        {
            var demo = Resources.Load<LevelCatalog>("DemoCatalog").levels[0];
            var game = new GameManager { Progress = progress };
            game.LoadLevel(demo);
            Assert.That(game.UseHint(), Is.EqualTo(HelpResult.NotEnoughSeeds));
            Assert.That(game.Current.PositionOf(0), Is.EqualTo(-1));
            for (var move = 0; move < demo.moveLimit; move++)
            {
                Assert.That(game.TryPlace(0, move % 2), Is.True);
            }

            Assert.That(game.Current.Status, Is.EqualTo(GameState.Lost));
            Assert.That(progress.TryGetUnfinished(out _), Is.False);
            Assert.That(game.UseExtraMoves(), Is.EqualTo(HelpResult.NotEnoughSeeds));
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Lost));

            progress.extraMoves = 1;
            Assert.That(game.UseExtraMoves(), Is.EqualTo(HelpResult.Applied));
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Playing));
            Assert.That(game.Current.MoveLimit, Is.EqualTo(demo.moveLimit + 3));
            Assert.That(progress.TryGetUnfinished(out var snapshot), Is.True);
            Assert.That(snapshot.movesUsed, Is.EqualTo(demo.moveLimit));
            Assert.That(snapshot.bonusUsed, Is.True);
            Assert.That(game.UseExtraMoves(), Is.EqualTo(HelpResult.Unavailable));

            progress.Abandon();
            Assert.That(progress.TryGetUnfinished(out _), Is.False);
        }

        [Test]
        public void HintThatWinsIsChargedOnceAndDoesNotCountAsACleanWin()
        {
            var demo = Resources.Load<LevelCatalog>("DemoCatalog").levels[0];
            var game = new GameManager { Progress = progress };
            game.LoadLevel(demo);
            progress.hints = game.Current.PlantCount;
            while (progress.hints > 0 && game.Current.Status == GameState.Playing)
            {
                var before = progress.hints;
                Assert.That(game.UseHint(), Is.EqualTo(HelpResult.Applied));
                Assert.That(progress.hints, Is.EqualTo(before - 1));
            }

            Assert.That(game.Current.Status, Is.EqualTo(GameState.Won));
            Assert.That(game.Current.MovesUsed, Is.Zero);
            Assert.That(progress.WinsWithoutHint, Is.Zero);
            Assert.That(progress.seeds, Is.EqualTo(30));
            Assert.That(progress.TryGetUnfinished(out _), Is.False);
        }
    }
}
