using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TreeMates
{
    public sealed class FmodLifetimeTests
    {
        private const string TensionLayer = "event:/Music/Layer_Tension";
        private const string JoyLayer = "event:/Music/Layer_Joy";

        private static readonly Regex CommandBufferGrowthWarning = new Regex(
            @"\A\[FMOD\] AsyncCommandBuffer::growBuffer : Growing command buffer to [0-9]+ bytes\. " +
            @"Initial command buffer size can be tuned to avoid dynamic growth using Studio::System::setAdvancedSettings\(\)\s*\z");

        private readonly List<string> unexpectedLogs = new List<string>();
        private GameAudio audio;
        private bool skipIntro;
        private string savedProgress;

        [SetUp]
        public void SaveTestState()
        {
            audio = GameAudio.EnsureInitialized();
            skipIntro = GameplayController.SkipIntroForTests;
            savedProgress = PlayerProgress.Shared.ToJson();
            GameplayController.SkipIntroForTests = true;
            PlayerProgress.Shared.settings.plantVoice = true;
        }

        [TearDown]
        public void RestoreTestState()
        {
            Application.logMessageReceived -= CaptureUnexpectedLog;
            audio.SetBackend(new FakeAudioBackend());
            audio.Bind(null);
            GameplayController.SkipIntroForTests = skipIntro;
            GameSession.ConsumeRequestedLevel();
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
        }

        [UnityTest]
        public IEnumerator RapidGameplayAndSceneChangesKeepFmodInstancesBounded()
        {
            unexpectedLogs.Clear();
            Application.logMessageReceived += CaptureUnexpectedLog;
            SceneManager.LoadScene(GameSession.StartScene);
            yield return null;
            yield return null;
            audio.SetBackend(new FmodAudioBackend(audio));
            var studio = RuntimeManager.StudioSystem;
            Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
            var events = ReadEvents(studio);

            for (var round = 0; round < 6; round++)
            {
                GameSession.RequestLevel("level-02");
                SceneManager.LoadScene(GameSession.GameplayScene);
                yield return null;
                yield return null;

                var game = UnityEngine.Object.FindObjectOfType<GameplayController>().Game;
                var board = game.Current;
                Assert.That(board.LevelId, Is.EqualTo("level-02"));
                // Keep the third plant in the tray so the swaps cannot solve the board.
                Assert.That(game.PickUp(1), Is.True);
                Assert.That(game.TryPlace(1, 1), Is.True);
                Assert.That(game.TryPlace(0, 0), Is.True);
                Assert.That(game.TryPlace(1, 0), Is.True, "Swap with an occupied pot.");
                Assert.That(board.PositionOf(0), Is.EqualTo(1), "The plants must exchange pots.");
                Assert.That(board.PositionOf(1), Is.EqualTo(0));
                Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
                Assert.That(Count(events[JoyLayer], JoyLayer), Is.EqualTo(1));

                // Every placement costs a move (GDD 2.4): the three above already spent three.
                for (var move = 3; move < board.MoveLimit; move++)
                {
                    var slot = board.PositionOf(1) == 0 ? 1 : 0;
                    Assert.That(game.TryPlace(1, slot), Is.True, $"Swap {move + 1} must reach the move limit.");
                    if (board.Moves.Remaining == 2)
                    {
                        Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
                        Assert.That(Count(events[TensionLayer], TensionLayer), Is.EqualTo(1));
                        CheckBounds(events, settled: false);
                    }
                }
                Assert.That(board.Status, Is.EqualTo(GameState.Lost));
                game.Restart();
                Assert.That(board.MovesUsed, Is.EqualTo(board.MoveLimit));
                for (var plant = 0; plant < board.PlantCount; plant++)
                {
                    Assert.That(board.PositionOf(plant), Is.EqualTo(-1), $"Plant {plant} must return to the tray.");
                }

                // Reproduce a burst within one Studio update, including rapid re-entry of the same loop.
                for (var tap = 0; tap < 40; tap++)
                {
                    audio.Play("event:/UI/U_tap");
                    audio.Play("event:/SFX/S_drop");
                }
                Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
                Assert.That(CheckBounds(events, settled: false), Is.GreaterThan(0), "The FMOD backend must play real events.");

                SceneManager.LoadScene(GameSession.StartScene);
                yield return null;
                yield return null;
                Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
                CheckBounds(events, settled: false);
            }

            yield return new WaitForSecondsRealtime(6f);
            Assert.That(studio.flushCommands(), Is.EqualTo(RESULT.OK));
            CheckBounds(events, settled: true);
            Assert.That(Count(events["event:/Music/M1_Menu"], "event:/Music/M1_Menu"), Is.EqualTo(1));
            Assert.That(unexpectedLogs, Is.Empty, "Unexpected logs:\n" + string.Join("\n", unexpectedLogs));
        }

        private void CaptureUnexpectedLog(string message, string stackTrace, LogType type)
        {
            // Info logs are fine; FMOD may also resize its command buffer during the stress burst.
            if (type == LogType.Log || type == LogType.Warning && CommandBufferGrowthWarning.IsMatch(message))
            {
                return;
            }

            unexpectedLogs.Add($"[{type}] {message}\n{stackTrace}");
        }

        private static Dictionary<string, EventDescription> ReadEvents(FMOD.Studio.System studio)
        {
            Assert.That(studio.getBankList(out var banks), Is.EqualTo(RESULT.OK));
            var events = new Dictionary<string, EventDescription>();
            foreach (var bank in banks)
            {
                Assert.That(bank.getEventList(out var descriptions), Is.EqualTo(RESULT.OK));
                foreach (var description in descriptions)
                {
                    Assert.That(description.getPath(out var path), Is.EqualTo(RESULT.OK));
                    events[path] = description;
                }
            }
            foreach (var name in new[] { "Pause", "Popup", "Result", "Intro" })
            {
                var path = "snapshot:/" + name;
                Assert.That(studio.getEvent(path, out var description), Is.EqualTo(RESULT.OK), path);
                events[path] = description;
            }
            Assert.That(events.ContainsKey(TensionLayer), Is.True, TensionLayer);
            Assert.That(events.ContainsKey(JoyLayer), Is.True, JoyLayer);
            Assert.That(events.Count, Is.GreaterThanOrEqualTo(54), "Expected 50 events and four snapshots.");
            return events;
        }

        private static int CheckBounds(Dictionary<string, EventDescription> events, bool settled)
        {
            var shots = 0;
            foreach (var entry in events)
            {
                var path = entry.Key;
                Assert.That(entry.Value.isOneshot(out var oneShot), Is.EqualTo(RESULT.OK), path);
                var count = Count(entry.Value, path);
                var limit = 1;
                if (oneShot && path != TensionLayer && path != JoyLayer &&
                    path.StartsWith("event:/", System.StringComparison.Ordinal))
                {
                    shots += count;
                    limit = settled ? 0 : ShotLimit(path);
                }
                else if (settled && path != "event:/Music/M1_Menu")
                {
                    limit = 0;
                }
                Assert.That(count, Is.LessThanOrEqualTo(limit), path);
            }
            Assert.That(shots, Is.LessThanOrEqualTo(settled ? 0 : 20), "Total FMOD one-shots.");
            return shots;
        }

        private static int Count(EventDescription description, string path)
        {
            Assert.That(description.getInstanceCount(out var count), Is.EqualTo(RESULT.OK), path);
            return count;
        }

        private static int ShotLimit(string path)
        {
            if (path == "event:/SFX/S_drop")
            {
                return 4;
            }
            return path.StartsWith("event:/Voice/", System.StringComparison.Ordinal) ? 3 : 2;
        }
    }
}
