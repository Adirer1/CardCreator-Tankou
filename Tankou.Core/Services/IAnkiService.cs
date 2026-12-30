namespace Tankou.Core.Services
{
    // Whether cards can be sent to Anki right now, and if not, why not. The two
    // failures need different words in front of the user: one is fixed by
    // installing an app, the other by tapping Allow.
    public enum AnkiAvailability
    {
        // AnkiDroid is not on the phone. Also what we see when the app forgets
        // to declare the provider in its manifest, since Android hides unnamed
        // packages and the two look identical from here.
        NotInstalled,

        // Installed, but the user has not granted access to its collection.
        PermissionNeeded,

        // Installed and granted.
        Ready,
    }

    public interface IAnkiService
    {
        AnkiAvailability CheckAvailability();

        // True when the permission ends up granted, including when it already
        // was. False when the user refuses, which is a normal answer and not an
        // error.
        Task<bool> RequestPermissionAsync();
    }
}
