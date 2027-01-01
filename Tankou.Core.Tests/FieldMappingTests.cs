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
                FieldMapping.Parse(
                    FieldMapping.Serialise(Kaishi, mapping),
                    Kaishi));
        }

        // The bug this whole format exists for. A field inserted anywhere but
        // the end used to shift every part after it up one, which is how the
        // word's reading ended up in "Word Meaning".
        [Fact]
        public void HoldsWhenAFieldIsInsertedInTheMiddle()
        {
            string[] before = { "Word", "WordReading", "Sentence" };

            string saved = FieldMapping.Serialise(
                before,
                new[] { CardPart.Word, CardPart.WordReading, CardPart.Sentence });

            string[] after = { "Word", "Word Meaning", "WordReading", "Sentence" };

            CardPart[] mapping = FieldMapping.Parse(saved, after);

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.None, mapping[1]);
            Assert.Equal(CardPart.WordReading, mapping[2]);
            Assert.Equal(CardPart.Sentence, mapping[3]);
        }

        [Fact]
        public void HoldsWhenFieldsAreReordered()
        {
            string[] before = { "Word", "Sentence" };

            string saved = FieldMapping.Serialise(
                before,
                new[] { CardPart.Word, CardPart.Sentence });

            CardPart[] mapping =
                FieldMapping.Parse(saved, new[] { "Sentence", "Word" });

            Assert.Equal(CardPart.Sentence, mapping[0]);
            Assert.Equal(CardPart.Word, mapping[1]);
        }

        [Fact]
        public void GuessesAFieldTheSaveHasNeverSeen()
        {
            string saved = FieldMapping.Serialise(
                new[] { "Word" },
                new[] { CardPart.Word });

            CardPart[] mapping =
                FieldMapping.Parse(saved, new[] { "Word", "Sentence" });

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.Sentence, mapping[1]);
        }

        // A saved None is a decision, so the guess must not overrule it.
        [Fact]
        public void LeavesAFieldTheUserEmptiedEmpty()
        {
            string[] fields = { "Word", "Sentence" };

            string saved = FieldMapping.Serialise(
                fields,
                new[] { CardPart.Word, CardPart.None });

            CardPart[] mapping = FieldMapping.Parse(saved, fields);

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.None, mapping[1]);
        }

        [Fact]
        public void DropsAFieldThatIsGone()
        {
            string[] before = { "Word", "WordReading" };

            string saved = FieldMapping.Serialise(
                before,
                new[] { CardPart.Word, CardPart.WordReading });

            CardPart[] mapping = FieldMapping.Parse(saved, new[] { "Word" });

            Assert.Single(mapping);
            Assert.Equal(CardPart.Word, mapping[0]);
        }

        [Fact]
        public void IgnoresTheCaseAndSpacingOfASavedName()
        {
            string saved = FieldMapping.Serialise(
                new[] { "Word Reading" },
                new[] { CardPart.WordReading });

            CardPart[] mapping =
                FieldMapping.Parse(saved, new[] { "word_reading" });

            Assert.Equal(CardPart.WordReading, mapping[0]);
        }

        [Fact]
        public void TreatsNonsenseAsNothingRatherThanThrowing()
        {
            CardPart[] mapping = FieldMapping.Parse(
                "word=Word,gibberish,sentence=99,=Sentence",
                new[] { "Word", "Sentence", "Notes" });

            Assert.Equal(CardPart.Word, mapping[0]);
            Assert.Equal(CardPart.Sentence, mapping[1]);
            Assert.Equal(CardPart.None, mapping[2]);
        }
    }
}
