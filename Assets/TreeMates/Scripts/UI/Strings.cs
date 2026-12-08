using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TreeMates
{
    public static class Strings
    {
        private static Dictionary<string, string> values;

        /// <summary>Gets the Vietnamese text for a key.</summary>
        public static string Get(string key)
        {
            if (values == null)
            {
                var table = Resources.Load<TextAsset>("Strings/vi");
                values = table ? Parse(table.bytes) : new Dictionary<string, string>();
            }

            if (values.TryGetValue(key, out var value))
            {
                return value;
            }

            Debug.LogWarning($"Missing Vietnamese string: {key}");
            return "#" + key;
        }

        /// <summary>Formats a Vietnamese string with the supplied arguments.</summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Get(key), args);
        }

        /// <summary>Reads a UTF-8 JSON object containing string keys and values.</summary>
        public static Dictionary<string, string> Parse(byte[] json)
        {
            var source = new UTF8Encoding(false, true).GetString(json);
            var position = source.Length > 0 && source[0] == '\uFEFF' ? 1 : 0;
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            Expect(source, ref position, '{');
            if (!Consume(source, ref position, '}'))
            {
                do
                {
                    var key = ReadString(source, ref position);
                    Expect(source, ref position, ':');
                    result.Add(key, ReadString(source, ref position));
                }
                while (Consume(source, ref position, ','));

                Expect(source, ref position, '}');
            }

            SkipWhitespace(source, ref position);
            if (position != source.Length)
            {
                throw new FormatException($"Unexpected content at position {position}.");
            }

            return result;
        }

        private static string ReadString(string source, ref int position)
        {
            Expect(source, ref position, '"');
            var value = new StringBuilder();
            while (position < source.Length)
            {
                var character = source[position++];
                if (character == '"')
                {
                    return value.ToString();
                }

                if (character < ' ')
                {
                    throw new FormatException($"Unescaped control character at position {position - 1}.");
                }

                value.Append(character == '\\' ? ReadEscape(source, ref position) : character);
            }

            throw new FormatException("Unterminated JSON string.");
        }

        private static char ReadEscape(string source, ref int position)
        {
            if (position < source.Length)
            {
                switch (source[position++])
                {
                    case '"':
                        return '"';
                    case '\\':
                        return '\\';
                    case '/':
                        return '/';
                    case 'b':
                        return '\b';
                    case 'f':
                        return '\f';
                    case 'n':
                        return '\n';
                    case 'r':
                        return '\r';
                    case 't':
                        return '\t';
                    case 'u':
                        if (source.Length - position >= 4 && ushort.TryParse(source.Substring(position, 4),
                            NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
                        {
                            position += 4;
                            return (char)code;
                        }

                        break;
                }
            }

            throw new FormatException($"Invalid JSON escape at position {position}.");
        }

        private static void Expect(string source, ref int position, char token)
        {
            if (!Consume(source, ref position, token))
            {
                throw new FormatException($"Expected '{token}' at position {position}.");
            }
        }

        private static bool Consume(string source, ref int position, char token)
        {
            SkipWhitespace(source, ref position);
            if (position >= source.Length || source[position] != token)
            {
                return false;
            }

            position++;
            return true;
        }

        private static void SkipWhitespace(string source, ref int position)
        {
            while (position < source.Length)
            {
                switch (source[position])
                {
                    case ' ':
                    case '\t':
                    case '\r':
                    case '\n':
                        position++;
                        break;
                    default:
                        return;
                }
            }
        }

        internal static string ChapterTitle(ChapterDefinition chapter)
        {
            if (chapter.chapterId == "chapter-" + chapter.index && chapter.index >= 1 && chapter.index <= 5)
            {
                var key = chapter.index switch
                {
                    1 => "chapterShop",
                    2 => "chapterGarden",
                    3 => "chapterBalcony",
                    4 => "chapterMarket",
                    _ => "chapterGreenhouse"
                };
                return Format("chapterTitle", chapter.index, Get(key));
            }

            var levelId = chapter.levels != null && chapter.levels.Length > 0 ? chapter.levels[0]?.levelId : null;
            return DemoTitle(levelId, Format("chapterTitle", chapter.index, chapter.displayName));
        }

        internal static string DemoTitle(string levelId, string fallback)
        {
            switch (levelId)
            {
                case "demo-d1":
                    return Format("chapterTitle", 1, Get("chapterShop"));
                case "demo-d2":
                    return Format("chapterTitle", 2, Get("chapterGarden"));
                case "demo-d3":
                    return Format("chapterTitle", 3, Get("chapterBalcony"));
                case "demo-d4":
                    return Format("chapterTitle", 4, Get("chapterMarket"));
                case "demo-d5":
                    return Format("chapterTitle", 5, Get("chapterGreenhouse"));
                default:
                    return fallback;
            }
        }
    }
}
