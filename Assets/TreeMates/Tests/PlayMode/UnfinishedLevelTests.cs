using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class UnfinishedLevelTests
    {
        [UnityTest]
        public IEnumerator ResumeAfterSceneChangeRestoresBoardAndBothHelpFlags()
        {
            var progress = PlayerProgress.Shared;
            var original = progress.ToJson();
            try
            {
                progress.ResetAll();
                progress.hints = 1;
                progress.extraMoves = 1;
                GameSession.RequestLevel("level-02");
                yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
                yield return null;

                var controller = Object.FindObjectOfType<GameplayController>();
                var hintBadge = GameObject.Find("HintButton").transform.Find("InventoryBadge");
                var movesBadge = GameObject.Find("AddMovesButton").transform.Find("InventoryBadge");
                Assert.That(hintBadge.gameObject.activeSelf && movesBadge.gameObject.activeSelf, Is.True);
                Assert.That(hintBadge.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("1"));
                Assert.That(movesBadge.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("1"));

                Assert.That(controller.Game.TryPlace(0, 0), Is.True);
                Assert.That(controller.Game.TryPlace(0, 1), Is.True);
                Assert.That(controller.Game.UseHint(), Is.EqualTo(HelpResult.Applied));
                Assert.That(controller.Game.UseExtraMoves(), Is.EqualTo(HelpResult.Applied));
                Assert.That(hintBadge.gameObject.activeSelf || movesBadge.gameObject.activeSelf, Is.False);

                var board = controller.State;
                var placements = new int[board.PlantCount];
                for (var i = 0; i < placements.Length; i++)
                {
                    placements[i] = board.PositionOf(i);
                }

                var persisted = PlayerProgress.FromJson(PlayerPrefs.GetString("TreeMates.PlayerProgress.Campaign60"));
                Assert.That(persisted.TryGetUnfinished(out var saved), Is.True);
                Assert.That(saved.movesUsed, Is.EqualTo(2));
                Assert.That(persisted.hints, Is.Zero);
                Assert.That(persisted.extraMoves, Is.Zero);

                GameObject.Find("HomeButton").GetComponent<Button>().onClick.Invoke();
                yield return null;
                yield return null;
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameSession.StartScene));

                JsonUtility.FromJsonOverwrite(persisted.ToJson(), progress);
                Assert.That(GameSession.RequestResume(), Is.True);
                yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
                yield return null;

                controller = Object.FindObjectOfType<GameplayController>();
                var restored = controller.State;
                Assert.That(restored.LevelId, Is.EqualTo("level-02"));
                Assert.That(restored.MovesUsed, Is.EqualTo(2));
                Assert.That(restored.Moves.BonusUsed && restored.HintUsed, Is.True);
                Assert.That(restored.MoveLimit, Is.EqualTo(board.MoveLimit));
                Assert.That(controller.Game.IsIntroPlaying, Is.False);
                foreach (var plant in Object.FindObjectsOfType<PlantRuntime>())
                {
                    var slot = placements[plant.Index];
                    Assert.That(restored.PositionOf(plant.Index), Is.EqualTo(slot));
                    if (slot < 0)
                    {
                        Assert.That(plant.CurrentSlot, Is.Null);
                    }
                    else
                    {
                        Assert.That(plant.CurrentSlot.Index, Is.EqualTo(slot));
                        Assert.That(plant.CurrentSlot.Occupant, Is.SameAs(plant));
                    }

                    Assert.That(plant.GetComponent<PlantView>().HintHighlighted, Is.False);
                }

                controller.Abandon();
                controller.SaveAttempt();
                Assert.That(controller.TryGetUnfinished(out _), Is.False);
            }
            finally
            {
                progress.ResetAll();
                JsonUtility.FromJsonOverwrite(original, progress);
                progress.Save();
            }
        }
    }
}
