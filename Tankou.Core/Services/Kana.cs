namespace Tankou.Core.Services
{
    // MeCab hands back readings in katakana, and furigana is written in
    // hiragana, so one conversion stands between the two.
    public static class Kana
    {
        // Only the small and large kana in this run have a hiragana twin. The
        // long vowel mark ー sits above it at U+30FC and is left alone, which is
        // right: it is written the same in either script.
        const char FirstKatakana = '\u30A1';
        const char LastKatakana = '\u30F6';
        const int ToHiragana = '\u3041' - '\u30A1';

        public static string ToHiraganaText(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            char[] characters = text.ToCharArray();
            bool changed = false;

            for (int i = 0; i < characters.Length; i++)
            {
                if (characters[i] >= FirstKatakana && characters[i] <= LastKatakana)
                {
                    characters[i] = (char)(characters[i] + ToHiragana);
                    changed = true;
                }
            }

            return changed ? new string(characters) : text;
        }
    }
}
