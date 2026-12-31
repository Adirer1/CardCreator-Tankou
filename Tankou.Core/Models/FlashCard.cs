namespace Tankou.Core.Models
{
    public sealed class FlashCard
    {
      
        public required string Word { get; set; }

  
        public string WordReading { get; set; } = string.Empty;

        // Nullable because the dictionary lookup is a later step, so cards will
        // exist without a meaning for a while.
        public string? TranslatedWord { get; set; }

        public required ExampleSentence Sentence { get; set; }

        public CardMedia? WordAudio { get; set; }
        public CardMedia? SentenceAudio { get; set; }
        public CardMedia? Picture { get; set; }

        public string? PitchAccentData { get; set; }
    }

    // The sentence split around the chosen word, which is how that word gets
    // emphasised inside the example sentence on the finished card. Anki has no
    // notion of a position within a field, so the exporter writes the emphasis
    // straight into the field text as prefix + <b>word</b> + suffix. Holding
    // the three parts rather than a sentence plus an offset means there is
    // nothing that can drift and point at the wrong characters.
    public sealed class ExampleSentence
    {
        // Legitimately empty when the word opens or closes the sentence, so
        // these default instead of being required.
        public string Prefix { get; set; } = string.Empty;

        // The word as it was actually written, 走った, so the sentence still
        // reads as the sentence.
        public required string Word { get; set; }

        public string Suffix { get; set; } = string.Empty;

        public string? Translation { get; set; }

        // The whole sentence in Anki's furigana syntax, 公園[こうえん]を...,
        // stored rather than derived because working it out needs a reading
        // per word and only the tokenizer has those. The word is not bolded in
        // here: ruby markup and bold tags fight, and the plain sentence field
        // already carries the emphasis.
        public string Furigana { get; set; } = string.Empty;

        // The whole sentence, derived rather than stored, so there is only one
        // copy of it to keep correct.
        public string Text => Prefix + Word + Suffix;
    }

    // A file bound for Anki's media folder. The field text that points at it,
    // [sound:name.mp3] or <img src="name.jpg">, is built by the exporter from
    // FileName and deliberately not stored here, or the same fact would live in
    // two places.
    public sealed class CardMedia
    {
        public required string FileName { get; set; }

        // Bytes rather than a path because neither of these is a file on disk
        // when it arrives: the audio comes from a web request and the picture
        // is a camera frame held in memory.
        public required byte[] Data { get; set; }
    }
}
