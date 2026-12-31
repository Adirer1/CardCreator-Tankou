namespace Tankou.Core.Services
{
    // A piece of a card that can be put into one of a note type's fields.
    //
    // Only what Tankou can actually produce today is listed. The meaning, the
    // pitch accent and the audio are coming, and they get entries here when
    // they exist, not before: offering the user a choice that silently fills
    // nothing would be worse than not offering it.
    public enum CardPart
    {
        None,
        Word,
        WordReading,
        WordFurigana,
        Sentence,
        SentenceMeaning,
        SentenceFurigana,
    }

    public static class CardParts
    {
        // In the order they are offered, with Nothing first so it reads as the
        // default rather than as an afterthought.
        public static readonly IReadOnlyList<CardPart> All = new[]
        {
            CardPart.None,
            CardPart.Word,
            CardPart.WordReading,
            CardPart.WordFurigana,
            CardPart.Sentence,
            CardPart.SentenceMeaning,
            CardPart.SentenceFurigana,
        };

        public static string Describe(CardPart part)
        {
            return part switch
            {
                CardPart.Word => "Word",
                CardPart.WordReading => "Word reading",
                CardPart.WordFurigana => "Word with furigana",
                CardPart.Sentence => "Sentence",
                CardPart.SentenceMeaning => "Sentence in English",
                CardPart.SentenceFurigana => "Sentence with furigana",
                _ => "Nothing",
            };
        }
    }
}
