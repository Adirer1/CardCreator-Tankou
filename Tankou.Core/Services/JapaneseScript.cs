using System;

namespace Tankou.Core.Services
{
    // Names the script a suggestion is written in, so the wheel can tell apart
    // characters the user cannot tell apart by shape.
    //
    // The homoglyph groups in Confusables are nearly all cross-script: ー is
    // katakana and 一 is a kanji, カ is katakana and 力 is a kanji, ヘ is
    // katakana and へ is hiragana. At camera resolution those pairs look
    // identical, so without the script there is nothing on screen to choose
    // between them. The groups whose members share a script, っ against つ or
    // the dakuten pairs, are the ones a person can already see.
    //
    // This needs no dictionary: a character's script is in its codepoint.
    public static class JapaneseScript
    {
        public const string Hiragana = "hiragana";
        public const string Katakana = "katakana";
        public const string Kanji = "kanji";

        // Empty when the text is blank, or when its characters do not all
        // share one script. A mixed suggestion comes from the alignment
        // carrying an extra character along, where the tag would say less
        // about the choice than the characters themselves do.
        public static string NameOf(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string name = NameOf(text[0]);
            for (int i = 1; i < text.Length; i++)
            {
                if (NameOf(text[i]) != name)
                {
                    return string.Empty;
                }
            }

            return name;
        }

        public static string NameOf(char character)
        {
            // The long vowel mark sits in the katakana block, which is what
            // makes it tell itself apart from the kanji for one.
            if (character >= '\u3041' && character <= '\u309F')
            {
                return Hiragana;
            }

            if ((character >= '\u30A0' && character <= '\u30FF')
                || (character >= '\u31F0' && character <= '\u31FF')
                || (character >= '\uFF66' && character <= '\uFF9F'))
            {
                return Katakana;
            }

            // The main ideograph block, then the extension before it, which
            // holds some rarer characters.
            if ((character >= '\u4E00' && character <= '\u9FFF')
                || (character >= '\u3400' && character <= '\u4DBF'))
            {
                return Kanji;
            }

            return string.Empty;
        }
    }
}
