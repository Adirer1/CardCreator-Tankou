using Android.Content;
using Android.Content.PM;
using Android.Database;
using Tankou.Core.Models;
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

        // Column and parameter names from AnkiDroid's FlashCardsContract.
        const string NoteTypeColumn = "mid";
        const string FieldsColumn = "flds";
        const string DeckQueryParameter = "deckId";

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

        public Task<AnkiNoteType?> ReadNoteTypeAsync()
        {
            return Task.Run(() =>
            {
                ContentResolver? resolver =
                    AndroidApplication.Context.ContentResolver;

                if (resolver == null)
                {
                    return null;
                }

                try
                {
                    return ReadTargetNoteType(resolver);
                }
                catch (Exception)
                {
                    // Nothing to show is the answer the page needs; it says so
                    // in its own words rather than showing a stack trace.
                    return null;
                }
            });
        }

        // Three provider calls: which note type Anki is on, which deck is
        // selected, then the insert. Off the UI thread, because all three cross
        // into another app's process and the collection can be large.
        public Task<AnkiAddResult> AddNoteAsync(FlashCard card)
        {
            return Task.Run(() => AddNote(card));
        }

        AnkiAddResult AddNote(FlashCard card)
        {
            ContentResolver? resolver =
                AndroidApplication.Context.ContentResolver;

            if (resolver == null)
            {
                return Failed("Android gave us no content resolver.");
            }

            try
            {
                AnkiNoteType? target = ReadTargetNoteType(resolver);

                if (target == null)
                {
                    return Failed(
                        "AnkiDroid would not say which note type to use.");
                }

                if (target.Fields.Count == 0)
                {
                    return Failed($"The note type {target.Name} has no fields.");
                }

                ReadTargetDeck(resolver, out long deckId, out string deckName);

                // The user's saved mapping, or the guess from the field names
                // when they have not been through the mapping page for this
                // note type yet.
                ContentValues values = new();
                values.Put(NoteTypeColumn, target.Id);
                values.Put(
                    FieldsColumn,
                    string.Join(
                        AnkiFields.Separator,
                        AnkiFields.Build(card, MappingStore.For(target))));

                Android.Net.Uri notes = Notes();

                // The deck rides as a query parameter rather than a value, and
                // is left off when Anki did not name one, so the note type's
                // own deck decides instead of us guessing.
                if (deckId > 0)
                {
                    notes = notes.BuildUpon()!
                        .AppendQueryParameter(
                            DeckQueryParameter,
                            deckId.ToString())!
                        .Build()!;
                }

                Android.Net.Uri? added = resolver.Insert(notes, values);

                if (added == null)
                {
                    // Anki returns nothing rather than throwing when it will
                    // not take the note, a duplicate first field being the
                    // usual reason.
                    return Failed(
                        "AnkiDroid refused the note. It may already have a "
                            + "card for this word.");
                }

                return new AnkiAddResult
                {
                    Added = true,
                    NoteType = target.Name,
                    Deck = deckName,
                };
            }
            catch (Java.Lang.SecurityException)
            {
                // Revoked between the check and the insert, or AnkiDroid's own
                // "allow other apps" setting is off, which the permission does
                // not cover.
                return Failed(
                    "AnkiDroid would not let us in. Check that its API access "
                        + "is enabled in its settings.");
            }
            catch (Exception error)
            {
                return Failed(error.Message);
            }
        }

        // The note type the user pinned in Tankou, or the one Anki is adding
        // with. A pinned note type that has since been deleted falls back to
        // Anki's rather than failing, since the user's real intent was to send
        // a card somewhere sensible.
        AnkiNoteType? ReadTargetNoteType(ContentResolver resolver)
        {
            long chosen = TargetStore.NoteTypeId;

            if (chosen != TargetStore.FollowAnki)
            {
                AnkiNoteType? pinned = ReadNoteTypeAt(resolver, $"models/{chosen}");

                if (pinned != null)
                {
                    return pinned;
                }
            }

            return ReadNoteTypeAt(resolver, "models/current");
        }

        AnkiNoteType? ReadNoteTypeAt(ContentResolver resolver, string path)
        {
            using ICursor? cursor = resolver.Query(
                Android.Net.Uri.Parse($"content://{Authority}/{path}")!,
                null,
                null,
                null,
                null);

            if (cursor == null || !cursor.MoveToFirst())
            {
                return null;
            }

            return ReadNoteTypeRow(cursor);
        }

        static AnkiNoteType ReadNoteTypeRow(ICursor cursor)
        {
            string joined =
                cursor.GetString(cursor.GetColumnIndexOrThrow("field_names"))
                ?? string.Empty;

            return new AnkiNoteType
            {
                Id = cursor.GetLong(cursor.GetColumnIndexOrThrow("_id")),
                Name = cursor.GetString(cursor.GetColumnIndexOrThrow("name"))
                    ?? string.Empty,

                // Field names arrive in one string on the same separator the
                // field values use, so their count is what says how many
                // values to send.
                Fields = joined.Length == 0
                    ? Array.Empty<string>()
                    : joined.Split(AnkiFields.Separator),
            };
        }

        // Best effort. A card with no deck still goes in, so a failure here is
        // not worth stopping for.
        void ReadTargetDeck(
            ContentResolver resolver,
            out long id,
            out string name)
        {
            id = 0;
            name = string.Empty;

            try
            {
                long chosen = TargetStore.DeckId;

                string path = chosen == TargetStore.FollowAnki
                    ? "selected_deck"
                    : $"decks/{chosen}";

                using ICursor? cursor = resolver.Query(
                    Android.Net.Uri.Parse($"content://{Authority}/{path}")!,
                    null,
                    null,
                    null,
                    null);

                if (cursor == null || !cursor.MoveToFirst())
                {
                    return;
                }

                id = cursor.GetLong(cursor.GetColumnIndexOrThrow("deck_id"));
                name = cursor.GetString(cursor.GetColumnIndexOrThrow("deck_name"))
                    ?? string.Empty;
            }
            catch (Exception)
            {
                // Left at nothing, and the insert goes ahead without a deck.
            }
        }

        public Task<IReadOnlyList<AnkiNoteType>> ReadNoteTypesAsync()
        {
            return Task.Run<IReadOnlyList<AnkiNoteType>>(() =>
            {
                List<AnkiNoteType> found = new();

                try
                {
                    ContentResolver? resolver =
                        AndroidApplication.Context.ContentResolver;

                    using ICursor? cursor = resolver?.Query(
                        Android.Net.Uri.Parse($"content://{Authority}/models")!,
                        null,
                        null,
                        null,
                        null);

                    if (cursor == null)
                    {
                        return found;
                    }

                    while (cursor.MoveToNext())
                    {
                        found.Add(ReadNoteTypeRow(cursor));
                    }
                }
                catch (Exception)
                {
                    // An empty list is what the page needs; it says so in its
                    // own words.
                }

                return found;
            });
        }

        public Task<IReadOnlyList<AnkiDeck>> ReadDecksAsync()
        {
            return Task.Run<IReadOnlyList<AnkiDeck>>(() =>
            {
                List<AnkiDeck> found = new();

                try
                {
                    ContentResolver? resolver =
                        AndroidApplication.Context.ContentResolver;

                    using ICursor? cursor = resolver?.Query(
                        Android.Net.Uri.Parse($"content://{Authority}/decks")!,
                        null,
                        null,
                        null,
                        null);

                    if (cursor == null)
                    {
                        return found;
                    }

                    while (cursor.MoveToNext())
                    {
                        found.Add(new AnkiDeck
                        {
                            Id = cursor.GetLong(
                                cursor.GetColumnIndexOrThrow("deck_id")),
                            Name = cursor.GetString(
                                cursor.GetColumnIndexOrThrow("deck_name"))
                                ?? string.Empty,
                        });
                    }
                }
                catch (Exception)
                {
                }

                return found;
            });
        }

        static Android.Net.Uri Notes()
        {
            return Android.Net.Uri.Parse($"content://{Authority}/notes")!;
        }

        static AnkiAddResult Failed(string problem)
        {
            return new AnkiAddResult { Added = false, Problem = problem };
        }
    }
}
