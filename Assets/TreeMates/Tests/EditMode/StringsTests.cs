using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace TreeMates
{
    public sealed class StringsTests
    {
        [Test]
        public void VietnameseTableParsesAndCoversLiteralLookups()
        {
            var text = Resources.Load<TextAsset>("Strings/vi");
            Assert.IsNotNull(text);
            var values = Strings.Parse(text.bytes);
            Assert.IsNotEmpty(values);
            var source = Path.Combine(Application.dataPath, "TreeMates", "Scripts");
            var lookup = new Regex(@"\bStrings\.(?:Get|Format)\s*\(\s*""([^""]+)""(?!\s*\+)");
            foreach (var file in Directory.GetFiles(source, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match match in lookup.Matches(File.ReadAllText(file)))
                {
                    var key = match.Groups[1].Value;
                    Assert.That(values.TryGetValue(key, out var translation) && !string.IsNullOrWhiteSpace(translation),
                        Is.True, $"{file}: {key}");
                }
            }
        }

        [Test]
        public void OnboardingDynamicKeysExistAndChapterDialogueFitsSixtyCharacters()
        {
            var values = Strings.Parse(Resources.Load<TextAsset>("Strings/vi").bytes);
            for (var chapter = 1; chapter <= 5; chapter++)
            {
                for (var line = 1; line <= 2; line++)
                {
                    var key = $"chapterDialogue{chapter}_{line}";
                    Assert.That(values.ContainsKey(key), Is.True, key);
                    Assert.That(values[key].Length, Is.InRange(1, 60), key);
                }
            }

            foreach (var key in new[] { "reset", "hint", "extra_moves", "near_two", "avoid_two" })
            {
                Assert.That(values["tutorial_" + key], Is.Not.Empty, key);
            }
            Assert.That(values["tutorialSprinkler"], Is.Not.Empty);
            Assert.That(values["tutorialSprinklerDiagonal"], Is.Not.Empty);
            for (var question = 0; question < 5; question++)
            {
                Assert.That(values["question" + question], Is.Not.Empty);
            }

            // GDD 4: wishes are explained with pictures only, so no wish sentence may come back.
            foreach (var key in new[] { "wishNear", "wishAvoid", "wishWet", "needAlone", "wishPositionEdge" })
            {
                Assert.That(values.ContainsKey(key), Is.False, key);
            }

        }

        [Test]
        public void FlatJsonDecodesEscapedKeysAndValues()
        {
            const string json = " { \"ti\\u1EBFng\": \"\\\"\\\\\\n\\u1EC7\\/\\t\\r\\b\\f\" } ";
            var values = Strings.Parse(Encoding.UTF8.GetBytes(json));
            Assert.AreEqual("\"\\\n\u1EC7/\t\r\b\f", values["ti\u1EBFng"]);
            Assert.IsEmpty(Strings.Parse(Encoding.UTF8.GetBytes("{}")));
        }

        [TestCase("{\"key\":\"\\u12XZ\"}")]
        [TestCase("{\"key\":\"value\",}")]
        [TestCase("{\"key\":true}")]
        [TestCase("{} {}")]
        public void FlatJsonRejectsMalformedInput(string json)
        {
            Assert.Throws<FormatException>(() => Strings.Parse(Encoding.UTF8.GetBytes(json)));
        }

        [Test]
        public void MissingKeyReturnsMarkerAndLogsWarning()
        {
            LogAssert.Expect(LogType.Warning, "Missing Vietnamese string: __missing_test_key__");
            Assert.AreEqual("#__missing_test_key__", Strings.Get("__missing_test_key__"));
            LogAssert.Expect(LogType.Warning, "Missing Vietnamese string: __missing_test_key__");
            Assert.AreEqual("#__missing_test_key__", Strings.Format("__missing_test_key__", 1));
        }

        [Test]
        public void DefaultTmpFontSupportsVietnameseTable()
        {
            var text = Resources.Load<TextAsset>("Strings/vi");
            Assert.IsNotNull(text);
            var font = TMP_Settings.defaultFontAsset;
            Assert.IsNotNull(font);
            var characters = Strings.Parse(text.bytes).Values.SelectMany(value => value)
                .Where(character => !char.IsWhiteSpace(character)).Distinct();
            foreach (var character in characters)
            {
                Assert.IsTrue(font.HasCharacter(character, true, true), $"U+{(int)character:X4} ({character})");
            }
        }
    }
}
