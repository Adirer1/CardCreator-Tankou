using Tankou.Core.Services;

namespace Tankou.Core.Tests
{
    public class AnkiFuriganaTests
    {
        [Fact]
        public void PutsTheReadingAfterTheKanji()
        {
            Assert.Equal("走[はし]っ", AnkiFurigana.Render("走っ", "ハシッ"));
        }

        [Fact]
        public void SpacesAGroupThatFollowsKana()
        {
            // Without the space Anki would read the ruby as belonging to "べ物".
            Assert.Equal("食[た]べ 物[もの]", AnkiFurigana.Render("食べ物", "タベモノ"));
        }

        [Fact]
        public void NeedsNoSpaceBeforeTheFirstGroup()
        {
            Assert.Equal("可哀想[かわいそう]", AnkiFurigana.Render("可哀想", "カワイソウ"));
        }

        [Fact]
        public void LeavesKanaAlone()
        {
            Assert.Equal("ビール", AnkiFurigana.Render("ビール", "ビール"));
        }

        [Fact]
        public void GivesBackTheWordWhenThereIsNoReading()
        {
            Assert.Equal("奥深い", AnkiFurigana.Render("奥深い", ""));
        }

        [Fact]
        public void SpacesAcrossWordBoundariesInASentence()
        {
            // The point of rendering the sentence in one pass: 走 starts a new
            // word but still follows を, so it needs its space.
            string rendered = AnkiFurigana.RenderSentence(new[]
            {
                ("公園", "コウエン"),
                ("を", "ヲ"),
                ("走っ", "ハシッ"),
                ("た", "タ"),
                ("。", ""),
            });

            Assert.Equal("公園[こうえん]を 走[はし]った。", rendered);
        }

        [Fact]
        public void KeepsWordsThatHaveNoReadingAtAll()
        {
            // Punctuation and unknown words come back from MeCab with nothing,
            // and must not vanish from the sentence.
            string rendered = AnkiFurigana.RenderSentence(new[]
            {
                ("犬", "イヌ"),
                ("？", ""),
            });

            Assert.Equal("犬[いぬ]？", rendered);
        }

        [Fact]
        public void GivesNothingForNoWords()
        {
            Assert.Equal(string.Empty, AnkiFurigana.RenderSentence(null));
        }
    }
}
