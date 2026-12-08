using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TreeMates
{
    [SetUpFixture]
    public sealed class GameplayTestLogging
    {
        public static List<string> Messages { get; } = new List<string>();
        private string savedProgress;

        [OneTimeSetUp]
        public void Subscribe()
        {
            savedProgress = PlayerProgress.Shared.ToJson();
            PlayerProgress.Shared.ResetAll();
            PlayerProgress.Shared.seeds = 1000;
            GameplayController.SkipIntroForTests = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [OneTimeTearDown]
        public void Unsubscribe()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameplayController.SkipIntroForTests = false;
            PlayerProgress.Shared.ResetAll();
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
        }
        private static void OnSceneLoaded(Scene scene,LoadSceneMode mode)
        {
            Messages.Clear();
            if(scene.name=="Gameplay")
            {
                var controller = Object.FindObjectOfType<GameplayController>();
                var catalog = controller != null ? controller.Catalog : null;
                var firstId = catalog?.levels[0].levelId;
                if (catalog != null && (catalog.chapters.Length == 0 || firstId.StartsWith("demo-d")))
                {
                    foreach (var level in catalog.levels)
                    {
                        var message = $"[TreeMates][Validation] {level.levelId} slots={level.slots.Length} " +
                            $"plants={level.plants.Length} MoveLimit={level.moveLimit} reference=VALID";
                        LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(message)));
                    }
                }
            }
            foreach(var root in scene.GetRootGameObjects()) foreach(var logger in root.GetComponentsInChildren<GameplayEventLogger>(true))
                logger.LogSink=message=> { Messages.Add(message); TestContext.Progress.WriteLine(message); };
        }
    }
}
