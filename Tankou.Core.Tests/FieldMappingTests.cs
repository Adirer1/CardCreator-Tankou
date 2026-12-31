using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    public class FieldMappingTests
    {
        // The note type that showed up the old positional mapping: the sentence
        // landed in Word Meaning and the English in Word Furigana.
        static readonly string[] Kaishi =
        {
            "Word",
            "WordReading",
            "Word Meaning",
            "Word Furigana",
            "Word Audio",
            "Sentence",
            "Sentence Meaning",
            "Sentence Furigana",
            "Sentence Audio",
            "Notes",
            "Pitch Accent",
            "Pitch Accent Notes",
        };

        [Fact]
        public void GuessesKaishiCorrectly()
        {
            CardPart[] mapping = FieldMapping.Guess(Kaishi);

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.WordReading, mapping[1]);
            Assert.Equal(CardPart.WordFurigana, mapping[3]);
            Assert.Equal(CardPart.Sentence, mapping[5]);
            Assert.Equal(CardPart.SentenceMeaning, mapping[6]);
            Assert.Equal(CardPart.SentenceFurigana, mapping[7]);
        }

        [Fact]
        public void LeavesFieldsItCannotFillAlone()
        {
            CardPart[] mapping = FieldMapping.Guess(Kaishi);

            // Word Meaning, the audio fields, the notes and the pitch accent.
            // Tankou has nothing for these yet, and the old positional mapping
            // put the sentence into the first of them.
            foreach (int field in new[] { 2, 4, 8, 9, 10, 11 })
            {
                Assert.Equal(CardPart.None, mapping[field]);
            }
        }

        [Fact]
        public void IgnoresSpacingUnderscoresAndCase()
        {
            CardPart[] mapping = FieldMapping.Guess(
                new[] { "word_reading", "SENTENCE MEANING", "Expression" });

            Assert.Equal(CardPart.WordReading, mapping[0]);
            Assert.Equal(CardPart.SentenceMeaning, mapping[1]);
            Assert.Equal(CardPart.Word, mapping[2]);
        }

        [Fact]
        public void DoesNotTreatWordMeaningAsASentenceMeaning()
        {
            CardPart[] mapping = FieldMapping.Guess(new[] { "Word Meaning" });

            Assert.Equal(CardPart.None, mapping[0]);
        }

        [Fact]
        public void HandlesABasicNoteType()
        {
            CardPart[] mapping = FieldMapping.Guess(new[] { "Front", "Back" });

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.Sentence, mapping[1]);
        }

        [Fact]
        public void UsesEachPartOnlyOnce()
        {
            CardPart[] mapping = FieldMapping.Guess(
                new[] { "Word", "Expression", "Term" });

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.None, mapping[1]);
            Assert.Equal(CardPart.None, mapping[2]);
        }

        [Fact]
        public void GivesNothingForANoteTypeItDoesNotRecognise()
        {
            CardPart[] mapping = FieldMapping.Guess(new[] { "表", "裏" });

            Assert.Equal(new[] { CardPart.None, CardPart.None }, mapping);
        }

        [Fact]
        public void SurvivesASaveAndLoad()
        {
            CardPart[] mapping = FieldMapping.Guess(Kaishi);

            Assert.Equal(
                mapping,
                FieldMapping.Parse(FieldMapping.Serialise(mapping), Kaishi.Length));
        }

        [Fact]
        public void KeepsWhatStillLinesUpWhenTheNoteTypeGrows()
        {
            string saved = FieldMapping.Serialise(
                new[] { CardPart.Word, CardPart.WordReading });

            CardPart[] mapping = FieldMapping.Parse(saved, 4);

            Assert.Equal(4, mapping.Length);
            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.WordReading, mapping[1]);
            Assert.Equal(CardPart.None, mapping[2]);
        }

        [Fact]
        public void DropsWhatNoLongerFitsWhenTheNoteTypeShrinks()
        {
            string saved = FieldMapping.Serialise(
                new[] { CardPart.Word, CardPart.WordReading, CardPart.Sentence });

            CardPart[] mapping = FieldMapping.Parse(saved, 2);

            Assert.Equal(2, mapping.Length);
            Assert.Equal(CardPart.Word, mapping[0]);
        }

        [Fact]
        public void TreatsNonsenseAsNothingRatherThanThrowing()
        {
            CardPart[] mapping = FieldMapping.Parse("Word,gibberish,99", 3);

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.None, mapping[1]);
            Assert.Equal(CardPart.None, mapping[2]);
        }
    }
}
