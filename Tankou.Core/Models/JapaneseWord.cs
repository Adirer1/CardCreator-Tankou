namespace Tankou.Core.Models
{
    // One word as MeCab found it in a sentence.
    public sealed class JapaneseWord
    {
        // What was written, 走った, which is what goes on screen and what keeps
        // the sentence reading as the sentence.
        public required string Surface { get; init; }

        // What a dictionary is keyed by, 走る. Falls back to Surface when
        // IPADIC has no dictionary form for the word, which is what it does for
        // anything it does not recognise.
        public required string DictionaryForm { get; init; }

        // In hiragana, and the reading MeCab chose for this word in this
        // sentence rather than the most common one. Empty for a word it does
        // not know.
        public required string Reading { get; init; }

        // IPADIC's own label: 名詞, 助詞, 動詞 and so on. Kept as MeCab's text
        // rather than an enum, because what the app does with it so far is
        // decide what not to offer as a card.
        public required string PartOfSpeech { get; init; }

        // MeCab had no entry and guessed from the characters. Worth knowing
        // because the dictionary form and reading are unreliable here.
        public bool IsUnknown { get; init; }
    }
}
