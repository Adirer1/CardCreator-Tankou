using System;
using System.Collections.Generic;

namespace Tankou.Core.Services
{
    // Characters OCR reads for one another. Unlike the readings, this knows
    // nothing about the image: it is a standing guess that applies everywhere,
    // which is why its suggestions rank below the readings in the wheel.
    //
    // It earns its place on the characters OCR gets steadily wrong. A reading
    // only offers an alternative where ML Kit flickered between two
    // characters, so a character it read the same wrong way in every frame has
    // nothing behind it. These pairs are the common cases of that.
    public static class Confusables
    {
        // Each string is a group whose characters are all read for each other,
        // so the pairs work in both directions without being listed twice.
        // Groups rather than pairs because some of these come in threes or
        // more: シ, ツ, ソ and ン are a single tangle, not two pairs.
        static readonly string[] Groups = new[]
        {
            // Small kana against their full size. The most common Japanese
            // misread there is: the difference is size alone, so it survives
            // no loss of resolution.
            "ぁあ", "ぃい", "ぅう", "ぇえ", "ぉお",
            "っつ", "ゃや", "ゅゆ", "ょよ", "ゎわ",
            "ァア", "ィイ", "ゥウ", "ェエ", "ォオ",
            "ッツ", "ャヤ", "ュユ", "ョヨ", "ヮワ",

            // The katakana that differ only in stroke angle.
            "シツソン",
            "クケ", "ウワ", "ヌス", "チテ",

            // Kana that a kanji is drawn the same way as.
            "カ力", "ロ口", "エ工", "ニ二", "ハ八", "ト卜", "タ夕", "ヘへ",

            // The long vowel mark against the kanji for one. The fullwidth and
            // ASCII hyphens are shaped the same way, but neither belongs in a
            // Japanese sentence, so offering them would only be a way to make
            // the text wrong.
            "ー一",

            // Dakuten and handakuten are small marks above the character and
            // are dropped or invented freely.
            "はばぱ", "ひびぴ", "ふぶぷ", "へべぺ", "ほぼぽ",
            "ハバパ", "ヒビピ", "フブプ", "ヘベペ", "ホボポ",
            "かが", "きぎ", "くぐ", "けげ", "こご",
            "さざ", "しじ", "すず", "せぜ", "そぞ",
            "ただ", "ちぢ", "つづ", "てで", "とど",
            "カガ", "キギ", "クグ", "ケゲ", "コゴ",
            "サザ", "シジ", "スズ", "セゼ", "ソゾ",
            "タダ", "チヂ", "ツヅ", "テデ", "トド",

            // Kanji that differ by one stroke or one dot.
            "大犬太", "未末", "土士", "千干", "人入", "日目", "刀刃",
        };

        // Built once from the groups, so a lookup is a dictionary hit rather
        // than a scan of every group on every tap.
        static readonly Dictionary<char, string[]> ByCharacter = Build();

        // The characters this one gets confused with, never including itself,
        // nearest relation first. Empty for anything the table says nothing
        // about, which is most characters.
        public static string[] For(char character)
        {
            if (ByCharacter.TryGetValue(character, out string[]? confusables))
            {
                return confusables;
            }

            return Array.Empty<string>();
        }

        static Dictionary<char, string[]> Build()
        {
            // The groups overlap, and a relation has to carry across the
            // overlap. っ is in the small kana group with つ, and つ is in the
            // dakuten group with づ, so っ has to be able to offer づ: a
            // dakuten that was dropped and a size that was misjudged is two
            // mistakes in one character, but it is the character that is
            // actually on the page. Treating each group on its own would stop
            // at つ and never reach it.
            Dictionary<char, HashSet<char>> neighbours = new Dictionary<char, HashSet<char>>();

            foreach (string group in Groups)
            {
                foreach (char character in group)
                {
                    if (!neighbours.TryGetValue(character, out HashSet<char>? adjacent))
                    {
                        adjacent = new HashSet<char>();
                        neighbours[character] = adjacent;
                    }

                    foreach (char other in group)
                    {
                        if (other != character)
                        {
                            adjacent.Add(other);
                        }
                    }
                }
            }

            // Walked outwards from each character, so the ones sharing a group
            // with it come before the ones reached through another character.
            // The wheel keeps that order, so a near relation is offered before
            // a distant one.
            Dictionary<char, string[]> built = new Dictionary<char, string[]>();
            foreach (char character in neighbours.Keys)
            {
                built[character] = WalkOutwards(character, neighbours);
            }

            return built;
        }

        static string[] WalkOutwards(char start, Dictionary<char, HashSet<char>> neighbours)
        {
            List<string> ordered = new List<string>();
            HashSet<char> seen = new HashSet<char> { start };
            Queue<char> queue = new Queue<char>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                char current = queue.Dequeue();

                foreach (char next in neighbours[current])
                {
                    if (seen.Add(next))
                    {
                        ordered.Add(next.ToString());
                        queue.Enqueue(next);
                    }
                }
            }

            return ordered.ToArray();
        }
    }
}
