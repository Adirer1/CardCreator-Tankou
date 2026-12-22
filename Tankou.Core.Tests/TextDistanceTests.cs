using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    public class TextDistanceTests
    {
        static string[] Align(string captured, string readingText)
        {
            int[,] grid = TextDistance.BuildGrid(captured, readingText);
            return TextDistance.BuildDifferenceArray(captured, readingText, grid);
        }

        [Fact]
        public void IdenticalTextsOfferEveryCharacterUnchanged()
        {
            Assert.Equal(
                new[] { "行", "っ", "た" },
                Align("行った", "行った"));
        }

        [Fact]
        public void ExtraCharacterInReadingAttachesToThePrecedingSlot()
        {
            Assert.Equal(
                new[] { "行っ", "た" },
                Align("行た", "行った"));
        }

        [Fact]
        public void CharacterMissingFromReadingOffersDeletion()
        {
            Assert.Equal(
                new[] { "行", "", "た" },
                Align("行った", "行た"));
        }

        [Fact]
        public void ExtraCharactersBeforeTheStartAttachToTheFirstSlot()
        {
            Assert.Equal(
                new[] { "行った" },
                Align("た", "行った"));
        }
    }
}
