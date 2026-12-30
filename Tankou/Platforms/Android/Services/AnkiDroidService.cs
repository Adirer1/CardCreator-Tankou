using Android.Content.PM;
using Tankou.Core.Services;
using AndroidApplication = Android.App.Application;

namespace Tankou.Services
{
    public class AnkiDroidService : IAnkiService
    {
        // AnkiDroid's content provider and the permission guarding it, spelled
        // out rather than taken from AnkiDroid's own api package: pulling in a
        // library for two strings is not worth it, and these are part of its
        // public contract, so they do not move.
        //
        // Both must also appear in Platforms/Android/AndroidManifest.xml, the
        // permission as uses-permission and the authority inside <queries>.
        public const string Authority = "com.ichi2.anki.flashcards";
        public const string CollectionPermission =
            "com.ichi2.anki.permission.READ_WRITE_DATABASE";

        // MAUI asks for permissions through a type rather than a string, so the
        // runtime knows to route the activity result back to us.
        sealed class CollectionAccess : Permissions.BasePlatformPermission
        {
            public override (string androidPermission, bool isRuntime)[]
                RequiredPermissions =>
                new[] { (CollectionPermission, true) };
        }

        public AnkiAvailability CheckAvailability()
        {
            // Null means AnkiDroid is absent, or that we failed to name its
            // authority in <queries> and Android is hiding it from us. Those are
            // indistinguishable from here, which is exactly why the manifest
            // entry is easy to forget and painful to debug.
            ProviderInfo? provider = AndroidApplication.Context.PackageManager?
                .ResolveContentProvider(Authority, PackageInfoFlags.MatchAll);

            if (provider == null)
            {
                return AnkiAvailability.NotInstalled;
            }

            // Asked of Android rather than remembered, since the user can revoke
            // it in Settings while the app is still running.
            bool granted = AndroidApplication.Context
                .CheckSelfPermission(CollectionPermission) == Permission.Granted;

            return granted
                ? AnkiAvailability.Ready
                : AnkiAvailability.PermissionNeeded;
        }

        public async Task<bool> RequestPermissionAsync()
        {
            PermissionStatus status =
                await Permissions.RequestAsync<CollectionAccess>();

            return status == PermissionStatus.Granted;
        }
    }
}
