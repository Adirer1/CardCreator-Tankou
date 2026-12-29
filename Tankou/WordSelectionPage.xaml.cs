using Microsoft.Maui.Controls.Shapes;
using Tankou.Core.Models;
using Tankou.Core.Services;
using Tankou.Services;

namespace Tankou
{
    // Shows the captured sentence broken into words, each in its own rectangle,
    // with its reading over the kanji and room above for a meaning.
    //
    // The sentence is finished by the time it gets here. Nothing on this page
    // edits it, which is what lets each word be a real view with its own
    // bounds: there are no character offsets to keep true, so none of the
    // caption's hit testing against the Android text layout is needed. A word
    // is simply tapped.
    public partial class WordSelectionPage : ContentPage
    {
        // Enough colours that no two neighbours share one, and muted enough
        // that white text stays readable on all of them. They say nothing about
        // the words, they only separate them, so they cycle by position and are
        // deliberately not tied to the part of speech: a colour that looked
        // meaningful would be read as meaning something.
        static readonly Color[] WordColours =
        {
            Color.FromArgb("#2B3A55"),
            Color.FromArgb("#4A3356"),
            Color.FromArgb("#55402B"),
            Color.FromArgb("#2B5247"),
            Color.FromArgb("#4A2B3A"),
        };

        static readonly Color Picked = Color.FromArgb("#C9A7FF");

        // Both rows are kept at a fixed height whether or not they have
        // anything in them, so that the words themselves line up along one
        // baseline. Without it a word with no kanji, and so no furigana, would
        // ride higher than the words either side of it.
        const double DetailHeight = 16;
        const double ReadingHeight = 14;

        // One word on screen: what MeCab said about it, the rectangle it is
        // drawn in, and the row above it that a tap fills in.
        sealed class WordCell
        {
            public required JapaneseWord Word { get; init; }
            public required Border Box { get; init; }
            public required Label Detail { get; init; }
        }

        readonly List<WordCell> cells = new();
        readonly string sentence;

        JapaneseTokenizer? tokenizer;
        int picked = -1;

        public WordSelectionPage(string sentence)
        {
            InitializeComponent();
            this.sentence = sentence ?? string.Empty;
            sentenceLabel.Text = this.sentence;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Built once. Coming back to this page from somewhere later should
            // not re-tokenize and lose whatever has been chosen on it.
            if (cells.Count == 0)
            {
                ShowWords();
            }
        }

        async void ShowWords()
        {
            if (sentence.Length == 0)
            {
                ShowStatus("Nothing was captured.");
                return;
            }

            IReadOnlyList<JapaneseWord> words;

            try
            {
                // The first call on a fresh install unpacks about 50MB, so it
                // reports what it is doing. Every call after it returns a
                // tokenizer that is already built.
                Progress<string> progress = new(ShowStatus);
                tokenizer = await DictionaryStore.GetTokenizerAsync(progress);
                words = tokenizer.Split(sentence);
            }
            catch (Exception error)
            {
                // Shown rather than swallowed: at this stage a failure here is
                // the dictionary not reaching the phone, and that is worth
                // seeing plainly rather than as an empty page.
                ShowStatus($"Could not load the dictionary.\n{error.Message}");
                return;
            }

            if (words.Count == 0)
            {
                ShowStatus("No words were found in this sentence.");
                return;
            }

            statusLabel.IsVisible = false;

            for (int i = 0; i < words.Count; i++)
            {
                wordFlow.Add(BuildWord(words[i], i));
            }
        }

        void ShowStatus(string message)
        {
            statusLabel.Text = message;
            statusLabel.IsVisible = true;
        }

        // One word: a coloured rectangle holding a row for its detail, its
        // reading, and the word itself, stacked.
        View BuildWord(JapaneseWord word, int position)
        {
            // The reading sits over each block of kanji separately rather than
            // over the whole word, so the kana already written underneath are
            // not spelled out again above it. Furigana works that out from the
            // reading MeCab chose for this word in this sentence.
            HorizontalStackLayout blocks = new()
            {
                Spacing = 0,
                HorizontalOptions = LayoutOptions.Center,
            };

            foreach (FuriganaSegment segment in Furigana.Split(word.Surface, word.Reading))
            {
                blocks.Add(new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        new Label
                        {
                            Text = segment.Reading,
                            FontSize = 10,
                            HeightRequest = ReadingHeight,
                            TextColor = Color.FromArgb("#B9B9C6"),
                            HorizontalTextAlignment = TextAlignment.Center,
                            HorizontalOptions = LayoutOptions.Center,
                        },
                        new Label
                        {
                            Text = segment.Text,
                            FontSize = 22,
                            TextColor = Colors.White,
                            HorizontalTextAlignment = TextAlignment.Center,
                            HorizontalOptions = LayoutOptions.Center,
                        },
                    },
                });
            }

            // Empty until the word is tapped, and eventually the meaning's row
            // once there is a dictionary to ask. The row is here now, and keeps
            // its height, so that filling it in moves nothing around.
            Label detail = new()
            {
                Text = string.Empty,
                FontSize = 11,
                HeightRequest = DetailHeight,
                TextColor = Color.FromArgb("#9AD7B0"),
                HorizontalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.Center,
            };

            // The stroke is there from the start and only transparent, the same
            // trick the caption border uses: turning a colour on costs no
            // layout, while turning a thickness on would reflow the sentence
            // under the finger.
            Border box = new()
            {
                BackgroundColor = WordColours[position % WordColours.Length],
                Stroke = Colors.Transparent,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Padding = new Thickness(7, 4),
                Margin = new Thickness(3, 3),
                Content = new VerticalStackLayout
                {
                    Spacing = 1,
                    Children = { detail, blocks },
                },
            };

            int index = cells.Count;
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) => Pick(index);
            box.GestureRecognizers.Add(tap);

            cells.Add(new WordCell { Word = word, Box = box, Detail = detail });

            return box;
        }

        // Picking a word outlines it and fills in its row with the dictionary
        // form and that form's own reading, which is the reading a card wants:
        // 走った is written, but 走る / はしる is the word being learned.
        void Pick(int index)
        {
            if (index < 0 || index >= cells.Count || index == picked)
            {
                return;
            }

            if (picked >= 0)
            {
                cells[picked].Box.Stroke = Colors.Transparent;
                cells[picked].Detail.Text = string.Empty;
            }

            picked = index;
            WordCell cell = cells[index];
            cell.Box.Stroke = Picked;
            cell.Detail.Text = Describe(cell.Word);
        }

        string Describe(JapaneseWord word)
        {
            // A word MeCab does not recognise has no dictionary form worth
            // showing, and saying so is more use than showing the surface back.
            if (word.IsUnknown)
            {
                return "not in the dictionary";
            }

            string reading = tokenizer?.ReadingOf(word.DictionaryForm) ?? string.Empty;

            // Kana words read as themselves, so the brackets would say nothing.
            if (reading.Length == 0 || reading == word.DictionaryForm)
            {
                return word.DictionaryForm;
            }

            return $"{word.DictionaryForm}（{reading}）";
        }
    }
}
