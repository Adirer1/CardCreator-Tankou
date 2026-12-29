using NMeCab.Specialized;
using Xunit.Abstractions;

namespace Tankou.Core.Tests
{
    // MeCab is the gate for everything after it: every later step assumes it
    // hands back usable words and dictionary forms. One test here asserts that
    // it does, and one only reports, because what IPADIC makes of real manga
    // dialogue is a thing to look at rather than a thing to pin down.
    public class MeCabTests
    {
        readonly ITestOutputHelper output;

        public MeCabTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        // LibNMeCab.IpaDicBin does not embed the dictionary. Its MSBuild
        // targets copy the files next to the binary, so the folder is found
        // from wherever the test assembly is running. None of this holds on
        // Android, where content is not an asset MeCab can open by path, which
        // is why getting the dictionary onto the phone is its own step.
        static string DictionaryDirectory =>
            Path.Combine(AppContext.BaseDirectory, "IpaDic");

        static MeCabIpaDicTagger CreateTagger()
        {
            // Checked rather than left to fail inside MeCab, because a missing
            // folder is the likeliest first failure here and the message
            // should say so instead of surfacing as a parse error.
            Assert.True(
                Directory.Exists(DictionaryDirectory),
                $"No dictionary at {DictionaryDirectory}. The content from "
                    + "LibNMeCab.IpaDicBin did not reach this project's output.");

            return MeCabIpaDicTagger.Create(DictionaryDirectory, Array.Empty<string>());
        }

        // Every field that matters later, in one line per word, so a failure is
        // read rather than guessed at.
        void Report(string sentence, MeCabIpaDicNode[] nodes)
        {
            output.WriteLine(sentence);
            output.WriteLine($"{nodes.Length} nodes");

            foreach (MeCabIpaDicNode node in nodes)
            {
                output.WriteLine(
                    $"  surface={node.Surface}"
                        + $" | dictionary={node.OriginalForm}"
                        + $" | reading={node.Reading}"
                        + $" | pos={node.PartsOfSpeech}"
                        + $" | stat={node.Stat}");
            }

            output.WriteLine(string.Empty);
        }

        // The point of step 4. A sentence of plain nouns would pass trivially
        // and prove nothing, so this one carries a conjugated verb and the
        // assertion is that MeCab undoes the conjugation: 走っ is written, 走る
        // is what a dictionary is keyed by. That property read is the whole
        // reason MeCab was chosen over porting a deinflection table.
        [Fact]
        public void GivesTheDictionaryFormOfAnInflectedWord()
        {
            using MeCabIpaDicTagger tagger = CreateTagger();

            MeCabIpaDicNode[] nodes = tagger.Parse("公園を走った。");
            Report("公園を走った。", nodes);

            MeCabIpaDicNode? verb = nodes
                .FirstOrDefault(node => node.OriginalForm == "走る");

            Assert.NotNull(verb);

            // If these matched, the word was not inflected and the test would
            // be saying nothing, which is the failure mode this step exists to
            // avoid.
            Assert.NotEqual(verb!.Surface, verb.OriginalForm);

            // Katakana, which is what the later lookups are keyed by. Cards
            // usually want hiragana, a codepoint shift to do when we get there.
            Assert.False(string.IsNullOrEmpty(verb.Reading));
        }

        // Words, not characters and not one blob. Checked separately because a
        // tokenizer that returned the whole sentence as a single node would
        // still pass the test above if it happened to carry a dictionary form.
        [Fact]
        public void SplitsASentenceIntoWords()
        {
            using MeCabIpaDicTagger tagger = CreateTagger();

            MeCabIpaDicNode[] nodes = tagger.Parse("公園を走った。");

            string[] surfaces = nodes
                .Where(node => node.Stat == NMeCab.MeCabNodeStat.Nor
                    || node.Stat == NMeCab.MeCabNodeStat.Unk)
                .Select(node => node.Surface)
                .ToArray();

            Report("公園を走った。", nodes);

            // 公園 stays whole, so the tokenizer is not splitting per
            // character, and it appears as its own node, so it is not
            // swallowing the sentence into one.
            Assert.Contains("公園", surfaces);
            Assert.True(surfaces.Length >= 4, $"only got: {string.Join(" / ", surfaces)}");
        }

        // No assertions on the result on purpose. IPADIC is old and knows
        // nothing of まじかよ, so this is here to show what it does with the
        // Japanese actually being scanned: which tokens come back Unk, and
        // whether a word it does not know costs us the words around it too.
        // That is the risk in this step, and it is read from the output rather
        // than decided in advance.
        [Fact]
        public void ReportsWhatItMakesOfRealDialogue()
        {
            using MeCabIpaDicTagger tagger = CreateTagger();

            string[] lines =
            {
                "まじかよ犬可哀想だな",
                "その油の仕掛けとやらはどこにある?",
            };

            foreach (string line in lines)
            {
                MeCabIpaDicNode[] nodes = tagger.Parse(line);
                Report(line, nodes);

                Assert.NotEmpty(nodes);
            }
        }
    }
}
