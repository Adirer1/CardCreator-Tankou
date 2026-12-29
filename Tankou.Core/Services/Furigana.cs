namespace Tankou.Core.Services
{
    // One run of a word, with the reading that belongs over it. Reading is
    // empty for kana, which is already readable and takes no furigana.
    public sealed class FuriganaSegment
    {
        public required string Text { get; init; }
        public required string Reading { get; init; }
    }

    // Puts a word's reading over the right characters of that word.
    //
    // MeCab gives a reading for the whole word, so 食べ物 arrives as たべもの.
    // Printing all four kana over all three characters is wrong: the べ is
    // already written underneath. Furigana belongs over the kanji only, which
    // means working out how much of the reading each block of kanji accounts
    // for. The kana in the word are what makes that possible, because they
    // appear in the reading too and anchor it in place.
    //
    // The reading used is whatever MeCab chose for that word in that sentence,
    // never a dictionary's most common one, so 行った reads いった rather than
    // おこなった.
    public static class Furigana
    {
        public static IReadOnlyList<FuriganaSegment> Split(string? surface, string? reading)
        {
            string text = surface ?? string.Empty;
            string sound = Kana.ToHiraganaText(reading);

            List<Run> runs = SplitIntoRuns(text);

            // Nothing to annotate, either because there is no kanji or because
            // MeCab had no reading to give, which is what happens for a word it
            // does not know.
            if (sound.Length == 0 || !runs.Any(run => run.IsKanji))
            {
                return One(text, string.Empty);
            }

            List<FuriganaSegment> segments = new(runs.Count);
            int at = 0;

            for (int i = 0; i < runs.Count; i++)
            {
                Run run = runs[i];

                if (!run.IsKanji)
                {
                    // Written kana has to be in the reading at exactly this
                    // point. Where it is not, the two do not describe the same
                    // word and guessing further would put kana over the wrong
                    // characters.
                    string written = Kana.ToHiraganaText(run.Text);
                    if (at + written.Length > sound.Length
                        || string.CompareOrdinal(sound, at, written, 0, written.Length) != 0)
                    {
                        return One(text, sound);
                    }

                    segments.Add(new FuriganaSegment
                    {
                        Text = run.Text,
                        Reading = string.Empty,
                    });

                    at += written.Length;
                    continue;
                }

                // How much of the reading a block of kanji accounts for cannot
                // be read off the characters, so it is found from the other
                // end: whatever sits before the kana that follow it.
                int end;
                if (i + 1 < runs.Count)
                {
                    string next = Kana.ToHiraganaText(runs[i + 1].Text);
                    end = sound.IndexOf(next, at, StringComparison.Ordinal);
                }
                else
                {
                    end = sound.Length;
                }

                // Not found, or found with nothing in between, which would
                // leave the kanji silent.
                if (end <= at)
                {
                    return One(text, sound);
                }

                segments.Add(new FuriganaSegment
                {
                    Text = run.Text,
                    Reading = sound.Substring(at, end - at),
                });

                at = end;
            }

            // Reading left over means the anchoring went wrong somewhere, even
            // though every step above looked fine on its own.
            if (at != sound.Length)
            {
                return One(text, sound);
            }

            return segments;
        }

        // The honest failure, and the reason this never throws: the whole
        // reading over the whole word. It is not placed correctly, but it is
        // not placed wrongly either, and the word stays readable.
        static IReadOnlyList<FuriganaSegment> One(string text, string reading)
        {
            return new[]
            {
                new FuriganaSegment { Text = text, Reading = reading },
            };
        }

        readonly struct Run
        {
            public Run(string text, bool isKanji)
            {
                Text = text;
                IsKanji = isKanji;
            }

            public string Text { get; }
            public bool IsKanji { get; }
        }

        static List<Run> SplitIntoRuns(string text)
        {
            List<Run> runs = new();
            int start = 0;

            for (int i = 1; i <= text.Length; i++)
            {
                if (i < text.Length && IsKanji(text[i]) == IsKanji(text[start]))
                {
                    continue;
                }

                runs.Add(new Run(text.Substring(start, i - start), IsKanji(text[start])));
                start = i;
            }

            return runs;
        }

        static bool IsKanji(char character)
        {
            // The iteration mark stands in for the kanji before it, so the
            // reading covers it as well and it has to group with the kanji
            // rather than break the run. JapaneseScript is deliberately not
            // changed to say so: the wheel's script tag reads it, and 々 is not
            // a kanji in the sense that tag means.
            if (character == '\u3005')
            {
                return true;
            }

            return JapaneseScript.NameOf(character) == JapaneseScript.Kanji;
        }
    }
}
