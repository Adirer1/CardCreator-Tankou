using Tankou.Core.Models;
using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    public class AnkiFieldsTests
    {
        static FlashCard Card()
        {
            return new FlashCard
            {
                Word = "走る",
                WordReading = "はしる",
                Sentence = new ExampleSentence
                {
                    Prefix = "公園を",
                    Word = "走っ",
                    Suffix = "た。",
                    Translation = "I ran in the park.",
                },
            };
        }

        [Fact]
        public void BoldsTheWordInsideTheSentence()
        {
            IReadOnlyList<string> values =
                AnkiFields.Build(Card(), new[] { CardPart.Sentence });

            Assert.Equal("公園を<b>走っ</b>た。", values[0]);
        }

        [Fact]
        public void PutsEachPartInTheFieldTheMappingNames()
        {
            // Kaishi's order, abbreviated: the word's meaning and furigana are
            // fields Tankou cannot fill yet and must leave alone.
            CardPart[] mapping =
            {
                CardPart.Word,
                CardPart.WordReading,
                CardPart.None,
                CardPart.None,
                CardPart.Sentence,
                CardPart.SentenceMeaning,
            };

            IReadOnlyList<string> values = AnkiFields.Build(Card(), mapping);

            Assert.Equal(
                new[]
                {
                    "走る",
                    "はしる",
                    string.Empty,
                    string.Empty,
                    "公園を<b>走っ</b>た。",
                    "I ran in the park.",
                },
                values);
        }

        [Fact]
        public void HonoursTheOrderTheMappingGives()
        {
            CardPart[] backwards =
            {
                CardPart.SentenceMeaning,
                CardPart.Word,
            };

            IReadOnlyList<string> values = AnkiFields.Build(Card(), backwards);

            Assert.Equal("I ran in the park.", values[0]);
            Assert.Equal("走る", values[1]);
        }

        [Fact]
        public void LeavesAMissingTranslationEmptyRatherThanNull()
        {
            FlashCard bare = new()
            {
                Word = "犬",
                Sentence = new ExampleSentence { Word = "犬" },
            };

            IReadOnlyList<string> values = AnkiFields.Build(
                bare,
                new[] { CardPart.SentenceMeaning, CardPart.WordReading });

            Assert.Equal(string.Empty, values[0]);
            Assert.Equal(string.Empty, values[1]);
        }

        [Fact]
        public void GivesNothingForANoteTypeWithNoFields()
        {
            Assert.Empty(AnkiFields.Build(Card(), Array.Empty<CardPart>()));
        }
    }
}
