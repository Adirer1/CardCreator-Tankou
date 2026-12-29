using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    // The readings come in as katakana, exactly as MeCab hands them over, so
    // these also cover the conversion on the way through.
    public class FuriganaTests
    {
        static string Describe(string surface, string reading)
        {
            return string.Join(" ", Furigana.Split(surface, reading)
                .Select(segment => segment.Reading.Length == 0
                    ? segment.Text
                    : $"{segment.Text}[{segment.Reading}]"));
        }

        // The point of the whole thing: the っ is already written, so it must
        // not be spelled out again above the 走.
        [Fact]
        public void KeepsWrittenKanaOutOfTheFurigana()
        {
            Assert.Equal("走[はし] っ", Describe("走っ", "ハシッ"));
        }

        // Kana in the middle, which is the case a single reading over the whole
        // word gets most obviously wrong.
        [Fact]
        public void SplitsAroundKanaInTheMiddle()
        {
            Assert.Equal("食[た] べ 物[もの]", Describe("食べ物", "タベモノ"));
        }

        [Fact]
        public void HandlesSeveralBlocksOfKanji()
        {
            Assert.Equal("立[た] ち 上[あ] がる", Describe("立ち上がる", "タチアガル"));
        }

        // All kanji, so the reading covers all of it.
        [Fact]
        public void PutsTheWholeReadingOverAnUnbrokenWord()
        {
            Assert.Equal("可哀想[かわいそう]", Describe("可哀想", "カワイソウ"));
        }

        [Fact]
        public void GivesKanaNoFurigana()
        {
            Assert.Equal("だ", Describe("だ", "ダ"));
            Assert.Equal("やら", Describe("やら", "ヤラ"));
        }

        // A word MeCab does not know comes back with no reading at all, which
        // must not become an empty strip above the word.
        [Fact]
        public void GivesNothingFuriganaWhenThereIsNoReading()
        {
            Assert.Equal("犬", Describe("犬", ""));
        }

        // When the reading cannot be anchored, the whole of it goes over the
        // whole word rather than over the wrong characters.
        [Fact]
        public void FallsBackWhenTheKanaDoNotMatch()
        {
            Assert.Equal("食べ物[まったくちがう]", Describe("食べ物", "マッタクチガウ"));
        }

        // The iteration mark repeats the kanji before it, so the reading covers
        // it too and it must not break the block.
        [Fact]
        public void TreatsTheIterationMarkAsPartOfTheKanji()
        {
            Assert.Equal("人々[ひとびと]", Describe("人々", "ヒトビト"));
        }

        [Fact]
        public void LeavesTheLongVowelMarkAlone()
        {
            Assert.Equal("ビール", Describe("ビール", "ビール"));
        }
    }
}
