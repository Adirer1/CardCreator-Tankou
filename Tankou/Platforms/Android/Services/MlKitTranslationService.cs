using Android.Gms.Extensions;
using Tankou.Core.Services;
using Xamarin.Google.MLKit.NL.Translate;

namespace Tankou.Services
{
    public class MlKitTranslationService : ITranslationService
    {
        // Building the client is not free, so there is only one for the app's life.
        readonly ITranslator translator = Translation.GetClient(
            new TranslatorOptions.Builder()
                .SetSourceLanguage(TranslateLanguage.Japanese)
                .SetTargetLanguage(TranslateLanguage.English)
                .Build());

        bool ready;

        public bool IsReady
        {
            get { return ready; }
        }

        public async Task<bool> SetUpAsync()
        {
            if (ready)
            {
                return true;
            }

            try
            {
                // No DownloadConditions, so this runs on any network. The pair
                // is around 30MB and arrives once, after which it is offline.
                await translator.DownloadModelIfNeeded().AsAsync();
                ready = true;
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine
                    ($"[Tankou] no translation model: {error.Message}");
            }

            return ready;
        }

        public async Task<string> TranslateAsync(string text)
        {
            if (!ready || string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            try
            {
                Java.Lang.String? english = await translator.Translate(text)
                    .AsAsync<Java.Lang.String>();
                return english?.ToString() ?? string.Empty;
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine
                    ($"[Tankou] translation failed: {error.Message}");
                return string.Empty;
            }
        }
    }
}
