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
                IReadOnlyList<string> fields =
                    AnkiFields.Build(card, MappingStore.For(target));

                // AnkiDroid does no duplicate checking of its own, in insert
                // or in bulkInsert, so this is the only thing standing between
                // the user and a second copy of a word they already have.
                if (AlreadyHas(resolver, target, fields))
                {
                    return new AnkiAddResult
                    {
                        Duplicate = true,
                        NoteType = target.Name,
                        Deck = deckName,
                    };
                }

                ContentValues values = new();
                values.Put(NoteTypeColumn, target.Id);
                values.Put(
                    FieldsColumn,
                    string.Join(AnkiFields.Separator, fields));

                // **Sent through bulkInsert, not insert, because the deck id
                // is only read there.** AnkiDroid's own contract says so of
                // DECK_ID_QUERY_PARAM: "Used only by bulkInsert()". A single
                // insert drops the parameter and files the cards under the
                // note type's own deck, so a chosen deck was being ignored
                // while the confirmation still named it.
                if (deckId > 0)
                {
                    Android.Net.Uri notes = Notes().BuildUpon()!
                        .AppendQueryParameter(
                            DeckQueryParameter,
                            deckId.ToString())!
                        .Build()!;

                    int count = resolver.BulkInsert(
                        notes,
                        new[] { values });

                    if (count < 1)
                    {
                        return Failed("AnkiDroid added nothing.");
                    }

                    return new AnkiAddResult
                    {
                        Added = true,
                        NoteType = target.Name,
                        Deck = deckName,
                    };
                }

                // No deck to aim at, so the note type's own deck decides. The
                // single insert always returns a uri when it succeeds and
                // throws when it does not, so there is nothing to test here.
                resolver.Insert(Notes(), values);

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
            catch (Java.Lang.IllegalStateException)
            {
                // AnkiDroid's own wording is "AnkiDroid storage is not
                // configured", which happens before its collection has been
                // opened for the first time.
                return Failed(
                    "AnkiDroid has not finished setting up its collection. "
                        + "Open it once, then try again.");
            }
            catch (Java.Lang.IllegalArgumentException problem)
            {
                // Thrown for a field count that does not match the note type,
                // and by bulkInsert for a filtered deck, which cannot hold
                // new cards.
                return Failed(
                    "AnkiDroid rejected the note: " + problem.Message);
            }
            catch (Exception error)
            {
                return Failed(error.Message);
            }
        }

        // Whether the collection already holds a note of this type with the
        // same sort field value.
        //
        // **Asked through notes_v2, not notes.** The plain notes uri takes an
        // Anki browser search string, which would mean quoting and escaping
        // whatever Japanese the user pointed a camera at. notes_v2 takes raw
        // SQL with bind arguments instead, so the word travels as a parameter
        // and nothing has to be escaped.
        //
        // `sfld` is the note's sort field, which is the field at the note
        // type's own sort_field_index. Comparing against that is exact, since
        // it is literally the string Anki stores there, and it is the column
        // Anki itself indexes.
        static bool AlreadyHas(
            ContentResolver resolver,
            AnkiNoteType target,
            IReadOnlyList<string> fields)
        {
            int sort = target.SortFieldIndex;

            if (sort < 0 || sort >= fields.Count)
            {
                return false;
            }

            string value = fields[sort];

            // Nothing of ours in the sort field, so there is nothing to
            // compare and an empty match would hit every such note.
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            try
            {
                using ICursor? cursor = resolver.Query(
                    Android.Net.Uri.Parse(
                        $"content://{Authority}/notes_v2")!,
                    new[] { "_id" },
                    "mid = ? AND sfld = ?",
                    new[] { target.Id.ToString(), value },
                    null);

                return cursor != null && cursor.MoveToFirst();
            }
            catch (Exception)
            {
                // A failed check must not block a card. Worst case the user
                // gets a second copy, which is what happened before this
                // existed at all.
                return false;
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

                // Which field Anki sorts and shows the note by, needed to
                // recognise a note we have already added.
                SortFieldIndex =
                    cursor.GetInt(
                        cursor.GetColumnIndexOrThrow("sort_field_index")),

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
