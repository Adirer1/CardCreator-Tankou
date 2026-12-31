using Tankou.Core.Models;

namespace Tankou.Core.Services
{
    // Turns a card into the list of field values for a note type, following the
    // mapping that says which part belongs in which field.
    public static class AnkiFields
    {
        // Anki's own separator between fields, inside one flds string.
        public const char Separator = '\u001f';

        public static IReadOnlyList<string> Build(
            FlashCard card,
            IReadOnlyList<CardPart>? mapping)
        {
            if (card == null || mapping == null || mapping.Count == 0)
            {
                return Array.Empty<string>();
            }

            string[] values = new string[mapping.Count];

            for (int i = 0; i < mapping.Count; i++)
            {
                values[i] = Value(card, mapping[i]);
            }

            return values;
        }

        static string Value(FlashCard card, CardPart part)
        {
            return part switch
            {
                CardPart.Word => card.Word,
                CardPart.WordReading => card.WordReading,

                // Worked out here rather than stored, since the word and its
                // reading are already on the card and the alignment is the
                // same calculation that draws furigana on the word page.
                CardPart.WordFurigana =>
                    AnkiFurigana.Render(card.Word, card.WordReading),

                CardPart.Sentence => Sentence(card.Sentence),
                CardPart.SentenceMeaning => card.Sentence.Translation ?? string.Empty,

                // Stored, because a reading per word is needed and only the
                // tokenizer has those.
                CardPart.SentenceFurigana => card.Sentence.Furigana,

                _ => string.Empty,
            };
        }

        // The sentence with the word bolded, which is the whole reason the card
        // keeps its three parts rather than one string. Anki has no idea where
        // the word is: it stores finished HTML, so the bolding is decided here
        // and baked in, the same way Yomitan does it.
        static string Sentence(ExampleSentence sentence)
        {
            if (sentence.Word.Length == 0)
            {
                return sentence.Text;
            }

            return sentence.Prefix + "<b>" + sentence.Word + "</b>" + sentence.Suffix;
        }
    }
}
