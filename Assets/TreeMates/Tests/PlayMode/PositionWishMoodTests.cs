using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TreeMates
{
    /// <summary>Drags plants into pots like a player and checks the glow against pot wishes and the face (GDD 2.3, 2.8).</summary>
    public sealed class PositionWishMoodTests
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator GlowingPotsMeetPotWishesAndAgreeWithTheFace()
        {
            GameSession.RequestLevel("c1-l01");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var problems = new StringBuilder();
            var drops = 0;
            var glowingDrops = 0;
            // Sample the first, sixth and eleventh boards of each chapter.
            foreach (var definition in catalog.levels.Where(item => item && item.levelIndex % 5 == 1))
            {
                for (var plantIndex = 0; plantIndex < definition.plants.Length; plantIndex += 3)
                {
                    for (var slotIndex = 0; slotIndex < definition.slots.Length; slotIndex++)
                    {
                        Assert.IsTrue(game.LoadLevel(definition.levelId), definition.levelId);
                        yield return null;
                        // Seat a neighbour first so relational wishes (near/avoid) are exercised too.
                        var neighbour = (plantIndex + 1) % definition.plants.Length;
                        var neighbourSlot = (slotIndex + 1) % definition.slots.Length;
                        if (neighbour != plantIndex && neighbourSlot != slotIndex)
                        {
                            Assert.IsTrue(game.Game.TryPlace(neighbour, neighbourSlot), definition.levelId);
                        }

                        var plant = Object.FindObjectsOfType<PlantRuntime>().Single(item => item.Index == plantIndex);
                        var slot = Object.FindObjectsOfType<SlotRuntime>().Single(item => item.Index == slotIndex);
                        var occupancy = game.State.OccupancySnapshot();
                        Assert.IsTrue(game.Placement.BeginDrag(plant), definition.levelId);
                        var glowing = slot.GetComponent<SlotView>().IsWishGlowing;
                        var expected = NeedEvaluator.FitsPot(definition, plantIndex, slotIndex);
                        game.Placement.TryResolve(plant, slot.transform.position);
                        yield return null;
                        drops++;
                        glowingDrops += glowing ? 1 : 0;
                        var where = $"{definition.levelId} plant {plantIndex} pot {slotIndex}";
                        if (game.State.PositionOf(plantIndex) != slotIndex)
                        {
                            problems.AppendLine($"{where}: dropped but sits at {game.State.PositionOf(plantIndex)}");
                            continue;
                        }

                        var shown = plant.GetComponent<PlantView>().Mood;
                        if (glowing != expected)
                        {
                            problems.AppendLine($"{where}: glow={glowing} but pot wishes say fits={expected}");
                        }

                        if (shown != game.State.MoodOf(plantIndex))
                        {
                            problems.AppendLine($"{where}: face {shown} but rules say {game.State.MoodOf(plantIndex)}");
                        }

                        // Only pot wishes: glow and a happy face go together. A failed pot wish never smiles.
                        var needs = plant.Definition.needs;
                        var onlyPotWishes = needs.Count > 0 && needs.TrueForAll(need => NeedEvaluator.IsPotWish(need.type));
                        var hasPotWish = needs.Exists(need => NeedEvaluator.IsPotWish(need.type));
                        if (needs.Count == 0 && (!glowing || shown != PlantMood.Happy))
                        {
                            problems.AppendLine($"{where}: a free plant should light every pot and smile");
                        }

                        if (onlyPotWishes && glowing != (shown == PlantMood.Happy))
                        {
                            problems.AppendLine($"{where}: glow={glowing} but face is {shown}");
                        }

                        if (hasPotWish && !glowing && shown == PlantMood.Happy)
                        {
                            problems.AppendLine($"{where}: no glow but face is happy");
                        }
                    }
                }
            }

            Debug.Log($"[PositionWishMood] drops={drops} glowing={glowingDrops} problems={problems.Length}\n{problems}");
            Assert.That(glowingDrops, Is.GreaterThan(0));
            Assert.AreEqual(0, problems.Length, problems.ToString());
        }
    }
}
