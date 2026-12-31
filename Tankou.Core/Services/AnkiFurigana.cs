using System.Text;

namespace Tankou.Core.Services
{
    // Renders furigana in Anki's own syntax, which a template shows with
    // {{furigana:Field}}.
    //
    // The format is kanji followed by its reading in square brackets, and **a
    // space before any group that is not at the start**. Anki uses that space
    // to find where one ruby group begins, so 食べ物 has to be written
    // "食[た]べ 物[もの]": without the space it would read the whole of "べ物"
    // as the thing being annotated.
    public static class AnkiFurigana
    {
        public static string Render(string? text, string? reading)
        {
            StringBuilder rendered = new();

            Append(rendered, text, reading);

            return rendered.ToString();
        }

        // A whole sentence, word by word with their own readings.
        //
        // **Not the words rendered separately and joined.** The space rule runs
        // across the whole string, so a word starting in kanji needs a space
        // before it even though it is the first group of its own word. Without
        // that, 公園を走った comes out as "公園[こうえん]を走[はし]った" and Anki
        // reads the ruby as belonging to "を走".
        public static string RenderSentence(
            IEnumerable<(string Surface, string Reading)>? words)
        {
            if (words == null)
            {
                return string.Empty;
            }

            StringBuilder rendered = new();

            foreach ((string surface, string reading) in words)
            {
                Append(rendered, surface, reading);
            }

            return rendered.ToString();
        }

        static void Append(StringBuilder rendered, string? text, string? reading)
        {
            IReadOnlyList<FuriganaSegment> segments =
                Furigana.Split(text, reading);

            if (segments.Count == 0)
            {
                // No reading to work from, the word is all kana, or it is
                // punctuation. The text itself is still the right answer; it
                // simply has nothing above it.
                rendered.Append(text);
                return;
            }

            foreach (FuriganaSegment segment in segments)
            {
                if (segment.Reading.Length == 0)
                {
                    rendered.Append(segment.Text);
                    continue;
                }

                // Not for the very first group, which cannot be mistaken for a
                // continuation of anything before it.
                if (rendered.Length > 0)
                {
                    rendered.Append(' ');
                }

                rendered
                    .Append(segment.Text)
                    .Append('[')
                    .Append(segment.Reading)
                    .Append(']');
            }
        }
    }
}
