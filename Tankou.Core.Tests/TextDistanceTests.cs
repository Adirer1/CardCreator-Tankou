using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    public class TextDistanceTests
    {
        [Fact]
        public void IdenticalStringsAreZeroApart()
        {
            Assert.Equal(0, TextDistance.Distance("all", "all"));
        }
        [Fact]
        public void DifferentStringsAreNotZeroApart()
        {
            Assert.Equal(5, TextDistance.Distance("kittanll", "all"));
        }
    }
}
