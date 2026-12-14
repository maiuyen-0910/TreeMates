using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TreeMates
{
    public sealed class ApprovedArtTests
    {
        [Serializable]
        private sealed class SpriteMap
        {
            public Sheet[] sheets;
            public Entry[] backgrounds;
            public Entry[] borders;
        }

        [Serializable]
        private sealed class Sheet
        {
            public Row[] rows;
        }

        [Serializable]
        private sealed class Row
        {
            public string[] names;
        }

        [Serializable]
        private sealed class Entry
        {
            public string name;
            public int[] border;
        }

        [Test]
        public void EveryMappedSpriteLoadsFromResources()
        {
            var map = ReadMap();
            var names = new HashSet<string>();
            foreach (var sheet in map.sheets)
            {
                foreach (var row in sheet.rows)
                {
                    foreach (var name in row.names)
                    {
                        AssertImported(names, name);
                    }
                }
            }

            foreach (var item in map.backgrounds)
            {
                AssertImported(names, item.name);
            }
        }

        [Test]
        public void StretchableSpritesHaveImportedBorders()
        {
            foreach (var item in ReadMap().borders)
            {
                var sprite = Resources.Load<Sprite>("Art/" + item.name);
                Assert.That(sprite, Is.Not.Null, item.name);
                Assert.That(sprite.border.x, Is.GreaterThan(0), item.name);
                Assert.That(sprite.border.y, Is.GreaterThan(0), item.name);
                Assert.That(sprite.border.z, Is.GreaterThan(0), item.name);
                Assert.That(sprite.border.w, Is.GreaterThan(0), item.name);
            }
        }

        [Test]
        public void MissingSpriteUsesFallbackAndWarnsOnlyOnce()
        {
            var name = "Tests/missing_" + Guid.NewGuid().ToString("N");
            var fallback = Resources.Load<Sprite>("Art/Icons/check");
            Assert.That(fallback, Is.Not.Null);
            LogAssert.Expect(LogType.Warning, "Missing Tree Mate art: Resources/Art/" + name);
            Assert.That(ArtLibrary.Load(name, () => fallback), Is.SameAs(fallback));
            Assert.That(ArtLibrary.Load(name, () => fallback), Is.SameAs(fallback));
            Assert.That(ArtLibrary.Load(name), Is.Not.Null);
            LogAssert.NoUnexpectedReceived();
        }

        private static SpriteMap ReadMap()
        {
            return JsonUtility.FromJson<SpriteMap>(
                File.ReadAllText(Path.Combine(Application.dataPath, "../tools/art/sprite_map.json")));
        }

        private static void AssertImported(HashSet<string> names, string name)
        {
            Assert.That(names.Add(name), Is.True, name);
            var imported = Resources.Load<Sprite>("Art/" + name);
            Assert.That(imported, Is.Not.Null, name);
            Assert.That(ArtLibrary.Load(name), Is.SameAs(imported), name);
        }
    }
}
