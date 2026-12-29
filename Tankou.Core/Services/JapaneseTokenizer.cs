using NMeCab;
using NMeCab.Specialized;
using Tankou.Core.Models;

namespace Tankou.Core.Services
{
    // Splits a sentence into words. Japanese is written without spaces, so
    // there is nothing to split on and a dictionary has to do it.
    //
    // MeCabIpaDicTagger rather than the plain MeCabTagger: the plain node hands
    // back only the surface and one comma separated feature string, while this
    // one exposes the dictionary form and the reading as properties.
    //
    // Creating one memory maps a 47MB dictionary, so it is worth making once
    // and keeping. The operating system then pages in only what each lookup
    // touches, which is what makes a dictionary this size reasonable on a
    // phone.
    public sealed class JapaneseTokenizer : IDisposable
    {
        // IPADIC writes a bare asterisk where it has no value for a field.
        const string Absent = "*";

        readonly MeCabIpaDicTagger tagger;

        public JapaneseTokenizer(string dictionaryDirectory)
        {
            tagger = MeCabIpaDicTagger.Create(dictionaryDirectory, Array.Empty<string>());
        }

        public IReadOnlyList<JapaneseWord> Split(string? sentence)
        {
            if (string.IsNullOrWhiteSpace(sentence))
            {
                return Array.Empty<JapaneseWord>();
            }

            MeCabIpaDicNode[] nodes = tagger.Parse(sentence);
            List<JapaneseWord> words = new(nodes.Length);

            foreach (MeCabIpaDicNode node in nodes)
            {
                // The sentence boundaries are not words, and neither is
                // anything with no text to show.
                if (node.Stat == MeCabNodeStat.Bos
                    || node.Stat == MeCabNodeStat.Eos
                    || string.IsNullOrEmpty(node.Surface))
                {
                    continue;
                }

                words.Add(new JapaneseWord
                {
                    Surface = node.Surface,
                    DictionaryForm = Value(node.OriginalForm) ?? node.Surface,
                    Reading = Kana.ToHiraganaText(Value(node.Reading)),
                    PartOfSpeech = Value(node.PartsOfSpeech) ?? string.Empty,
                    IsUnknown = node.Stat == MeCabNodeStat.Unk,
                });
            }

            return words;
        }

        static string? Value(string? field)
        {
            if (string.IsNullOrEmpty(field) || field == Absent)
            {
                return null;
            }

            return field;
        }

        public void Dispose()
        {
            tagger.Dispose();
        }
    }
}
