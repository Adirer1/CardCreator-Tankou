using System.Text;

namespace Tankou.Core.Services
{
    // Which card part goes into which of a note type's fields, one entry per
    // field, in the note type's own order.
    //
    // Anki attaches no meaning to field names: a note type is a list of labels
    // a human typed and a template that uses them. So the only honest options
    // are to recognise the names people actually use, and to let the user fix
    // it when we have not seen theirs.
    public static class FieldMapping
    {
        // Matched on the name with spaces, underscores and hyphens removed and
        // the case dropped, so "Word Reading", "word_reading" and "WordReading"
        // are the same thing.
        //
        // **Matched whole, never by contains.** "Word Meaning" contains
        // "meaning" but is the word's definition, which Tankou cannot fill yet,
        // and a contains rule would quietly put the sentence's English there.
        // That is the exact mistake this replaces.
        static readonly Dictionary<string, CardPart> Known = new()
        {
            ["word"] = CardPart.Word,
            ["expression"] = CardPart.Word,
            ["term"] = CardPart.Word,
            ["vocab"] = CardPart.Word,
            ["vocabulary"] = CardPart.Word,
            ["targetword"] = CardPart.Word,
            ["front"] = CardPart.Word,

            ["wordreading"] = CardPart.WordReading,
            ["reading"] = CardPart.WordReading,
            ["kana"] = CardPart.WordReading,
            ["pronunciation"] = CardPart.WordReading,

            ["wordfurigana"] = CardPart.WordFurigana,
            ["furigana"] = CardPart.WordFurigana,

            ["sentence"] = CardPart.Sentence,
            ["examplesentence"] = CardPart.Sentence,
            ["example"] = CardPart.Sentence,
            ["context"] = CardPart.Sentence,
            ["back"] = CardPart.Sentence,

            ["sentencemeaning"] = CardPart.SentenceMeaning,
            ["sentencetranslation"] = CardPart.SentenceMeaning,
            ["sentenceenglish"] = CardPart.SentenceMeaning,
            ["translation"] = CardPart.SentenceMeaning,

            ["sentencefurigana"] = CardPart.SentenceFurigana,
        };

        public static CardPart[] Guess(IReadOnlyList<string>? fieldNames)
        {
            if (fieldNames == null || fieldNames.Count == 0)
            {
                return Array.Empty<CardPart>();
            }

            CardPart[] mapping = new CardPart[fieldNames.Count];
            HashSet<CardPart> taken = new();

            for (int i = 0; i < fieldNames.Count; i++)
            {
                if (!Known.TryGetValue(Normalise(fieldNames[i]), out CardPart part))
                {
                    continue;
                }

                // One part to one field. A note type with both "Word" and
                // "Expression" would otherwise put the word in both, and the
                // first name wins because it came first in the user's own
                // field order.
                if (!taken.Add(part))
                {
                    continue;
                }

                mapping[i] = part;
            }

            return mapping;
        }

        static string Normalise(string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            StringBuilder plain = new(name.Length);

            foreach (char letter in name)
            {
                if (char.IsLetterOrDigit(letter))
                {
                    plain.Append(char.ToLowerInvariant(letter));
                }
            }

            return plain.ToString();
        }

        public static string Serialise(IReadOnlyList<CardPart>? mapping)
        {
            if (mapping == null)
            {
                return string.Empty;
            }

            return string.Join(",", mapping);
        }

        // Read back against the note type as it is now. A note type whose
        // fields have been added to or renamed since gives a mapping of the
        // wrong length, and the saved entries that still line up are kept
        // rather than the whole thing being thrown away.
        public static CardPart[] Parse(string? saved, int fieldCount)
        {
            CardPart[] mapping = new CardPart[Math.Max(0, fieldCount)];

            if (string.IsNullOrEmpty(saved) || fieldCount <= 0)
            {
                return mapping;
            }

            string[] parts = saved.Split(',');

            for (int i = 0; i < mapping.Length && i < parts.Length; i++)
            {
                if (Enum.TryParse(parts[i], out CardPart part)
                    && Enum.IsDefined(part))
                {
                    mapping[i] = part;
                }
            }

            return mapping;
        }
    }
}
