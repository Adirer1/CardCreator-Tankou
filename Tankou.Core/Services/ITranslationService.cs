namespace Tankou.Core.Services
{
    // Turns a captured Japanese sentence into English.
    public interface ITranslationService
    {
        bool IsReady { get; }

        // Downloads the model, which needs a network once. False just means
        // no translation this run.
        Task<bool> PrepareAsync();

        // Empty if there is none. The caller drops answers to sentences it has
        // already changed.
        Task<string> TranslateAsync(string text);
    }
}
