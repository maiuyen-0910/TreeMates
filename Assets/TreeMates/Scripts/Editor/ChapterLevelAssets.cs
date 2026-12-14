using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TreeMates
{
    internal static class ChapterLevelAssets
    {
        internal const string LevelsFolder = "Assets/TreeMates/ScriptableObjects/Levels";
        private const string CatalogPath = "Assets/TreeMates/Resources/GameCatalog.asset";
        private static readonly string[] Names = { "Tiệm cây", "Vườn", "Ban công", "Chợ hoa", "Nhà kính" };
        private static readonly string[] DayColors = { "FFF6E5", "D8EFC8", "CDEBFA", "CDEBFA", "D8EFC8" };
        private static readonly string[] NightColors = { "2B3352", "2B3352", "2B3352", "3D3560", "3D3560" };

        [MenuItem("TreeMates/Levels/Import approved levels...")]
        private static void OpenGenerator()
        {
            EditorWindow.GetWindow<ChapterGeneratorWindow>("Import levels");
        }

        // Dòng lệnh: -executeMethod TreeMates.ChapterLevelAssets.GenerateAllFromCommandLine
        public static void GenerateAllFromCommandLine()
        {
            Generate(1, 5);
        }

        internal static void Generate(int first, int last)
        {
            var drafts = new LevelDefinition[5][];
            try
            {
                // Finish generation and validation before changing existing assets.
                for (var chapter = first; chapter <= last; chapter++)
                {
                    drafts[chapter - 1] = ChapterLevelGenerator.Generate(chapter);
                    foreach (var level in drafts[chapter - 1])
                    {
                        var result = LevelValidator.Validate(level);
                        if (!result.IsValid)
                        {
                            throw new InvalidOperationException(level.levelId + ": " + string.Join("; ", result.Errors));
                        }
                    }
                }

                foreach (var level in drafts.Where(group => group != null).SelectMany(group => group))
                {
                    var target = GetOrCreate<LevelDefinition>($"{LevelsFolder}/{level.levelId}.asset");
                    SaveDraft(level, target, true);
                }

                RebuildCatalog();
                AssetDatabase.SaveAssets();
                WriteReport();
            }
            finally
            {
                foreach (var level in drafts.Where(group => group != null).SelectMany(group => group))
                {
                    ChapterLevelGenerator.DestroyDraft(level);
                }
            }
        }

        internal static void SaveDraft(LevelDefinition draft, LevelDefinition target, bool pruneGenerated = false)
        {
            var children = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(target))
                .Where(AssetDatabase.IsSubAsset).ToArray();
            var slots = draft.slots.Select(slot => SaveChild(slot, target, children)).ToArray();
            var plants = draft.plants.Select(plant => SaveChild(plant, target, children)).ToArray();
            var assetName = target.name;
            EditorUtility.CopySerialized(draft, target);
            target.name = assetName;
            target.slots = slots;
            target.plants = plants;
            if (pruneGenerated)
            {
                foreach (var child in children)
                {
                    if ((child is SlotDefinition slot && slot.name.StartsWith("Pot_") && !slots.Contains(slot)) ||
                        (child is PlantDefinition plant && plant.name.StartsWith("Plant_") && !plants.Contains(plant)))
                    {
                        Object.DestroyImmediate(child, true);
                    }
                }
            }
            EditorUtility.SetDirty(target);
        }

        private static T SaveChild<T>(T source, LevelDefinition target, Object[] children) where T : ScriptableObject
        {
            var child = children.OfType<T>().FirstOrDefault(item => item.name == source.name);
            if (child == null)
            {
                child = ScriptableObject.CreateInstance<T>();
                AssetDatabase.AddObjectToAsset(child, target);
            }

            EditorUtility.CopySerialized(source, child);
            child.name = source.name;
            EditorUtility.SetDirty(child);
            return child;
        }

        private static readonly float[] BoardAreaTops = { .32f, .32f, .34f, .40f, .37f };

        private static void RebuildCatalog()
        {
            var catalog = GetOrCreate<LevelCatalog>(CatalogPath);
            var chapters = new ChapterDefinition[5];
            for (var i = 0; i < chapters.Length; i++)
            {
                var number = i + 1;
                var path = $"{LevelsFolder}/Chapter_{number}.asset";
                var chapter = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(path);
                if (!chapter)
                {
                    chapter = GetOrCreate<ChapterDefinition>(path);
                    chapter.boardAreaTop = BoardAreaTops[i];
                }
                chapter.chapterId = $"chapter-{number}";
                chapter.index = number;
                chapter.displayName = Names[i];
                ColorUtility.TryParseHtmlString("#" + DayColors[i], out chapter.dayBackground);
                ColorUtility.TryParseHtmlString("#" + NightColors[i], out chapter.nightBackground);
                chapter.levels = Enumerable.Range(1, LevelCatalog.LevelsPerChapter)
                    .Select(index => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelsFolder}/c{number}-l{index:00}.asset"))
                    .Where(level => level != null).ToArray();
                chapters[i] = chapter;
                EditorUtility.SetDirty(chapter);
            }

            catalog.chapters = chapters;
            catalog.levels = chapters.SelectMany(chapter => chapter.levels).ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static void WriteReport()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Directory.CreateDirectory("Logs/TreeMates");
            using (var writer = new StreamWriter("Logs/TreeMates/difficulty.csv"))
            {
                writer.WriteLine("levelId,chapter,index,kind,environment,pots,averageNeeds,solutions,capped,timedOut,minMoves,moveLimit,score");
                foreach (var level in catalog.levels)
                {
                    var difficulty = LevelDifficulty.Analyze(level);
                    writer.WriteLine(FormattableString.Invariant(
                        $"{level.levelId},{level.chapterIndex},{level.levelIndex},{level.kind},{level.environment},{level.slots.Length},{difficulty.AverageNeeds:F3},{difficulty.Search.SolutionCount},{difficulty.Search.ReachedSolutionLimit},{difficulty.Search.TimedOut},{difficulty.EstimatedMinimumMoves},{level.moveLimit},{difficulty.Score:F3}"));
                }
            }
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                asset.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }
    }
}
