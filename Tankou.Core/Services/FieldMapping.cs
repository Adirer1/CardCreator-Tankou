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

        // Saved **against the field's name, never its position.** An earlier
        // version wrote a bare list in field order, which silently broke the
        // moment a field was inserted anywhere but the end: every part after
        // the new field shifted up one, so the word's reading could land in
        // the word's meaning. Anki lets fields be added, removed and reordered
        // at any time, so position is not a stable key.
        //
        // Names are normalised the same way the guesses are, so they contain
        // only letters and digits. That is what makes "=" and "," safe to use
        // as separators here.
        public static string Serialise(
            IReadOnlyList<string>? fieldNames,
            IReadOnlyList<CardPart>? mapping)
        {
            if (fieldNames == null || mapping == null)
            {
                return string.Empty;
            }

            List<string> pairs = new();

            for (int i = 0; i < fieldNames.Count && i < mapping.Count; i++)
            {
                string name = Normalise(fieldNames[i]);

                if (name.Length == 0)
                {
                    continue;
                }

                pairs.Add($"{name}={mapping[i]}");
            }

            return string.Join(",", pairs);
        }

        // Read back against the note type as it stands now. A field that was
        // renamed loses its saved entry and is guessed afresh, which is the
        // same thing that happens to a field that is new.
        public static CardPart[] Parse(
            string? saved,
            IReadOnlyList<string>? fieldNames)
        {
            if (fieldNames == null || fieldNames.Count == 0)
            {
                return Array.Empty<CardPart>();
            }

            CardPart[] mapping = new CardPart[fieldNames.Count];

            if (string.IsNullOrEmpty(saved))
            {
                return mapping;
            }

            Dictionary<string, CardPart> byName = Read(saved);
            HashSet<CardPart> taken = new();

            // What the user chose, matched by name.
            for (int i = 0; i < fieldNames.Count; i++)
            {
                if (!byName.TryGetValue(Normalise(fieldNames[i]),
                        out CardPart part)
                    || part == CardPart.None)
                {
                    continue;
                }

                // Two fields can normalise to the same name, so a part is
                // still only handed out once.
                if (taken.Add(part))
                {
                    mapping[i] = part;
                }
            }

            // Fields the save knows nothing about are guessed, so adding a
            // field in Anki arrives already filled in rather than blank. A
            // part the user already placed is never taken from them.
            CardPart[] guessed = Guess(fieldNames);

            for (int i = 0; i < fieldNames.Count; i++)
            {
                if (mapping[i] != CardPart.None
                    || byName.ContainsKey(Normalise(fieldNames[i]))
                    || guessed[i] == CardPart.None)
                {
                    continue;
                }

                if (taken.Add(guessed[i]))
                {
                    mapping[i] = guessed[i];
                }
            }

            return mapping;
        }

        static Dictionary<string, CardPart> Read(string saved)
        {
            Dictionary<string, CardPart> byName = new();

            foreach (string pair in saved.Split(','))
            {
                int split = pair.IndexOf('=');

                if (split <= 0 || split == pair.Length - 1)
                {
                    continue;
                }

                string name = pair.Substring(0, split);

                if (!Enum.TryParse(pair.Substring(split + 1),
                        out CardPart part)
                    || !Enum.IsDefined(part))
                {
                    continue;
                }

                byName[name] = part;
            }

            return byName;
        }
    }
}
