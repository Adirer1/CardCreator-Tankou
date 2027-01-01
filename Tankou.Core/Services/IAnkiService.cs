using Tankou.Core.Models;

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

    // What came of adding a card. Carries where it went, so the app can say
    // "added to Mining" rather than just "done", and carries the reason when it
    // did not, since every failure here is something the user can act on.
    public sealed class AnkiAddResult
    {
        public bool Added { get; init; }

        // The word is already in the collection, so nothing was added. Not a
        // failure and not worth a "Problem": it is the answer the user wants,
        // and AnkiDroid will not tell them, since it does no duplicate
        // checking of its own on either insert path.
        public bool Duplicate { get; init; }

        public string? NoteType { get; init; }
        public string? Deck { get; init; }
        public string? Problem { get; init; }
    }

    // The note type Anki is currently adding with, which is what the mapping
    // page shows and what a card is built against.
    public sealed class AnkiNoteType
    {
        public required long Id { get; init; }
        public required string Name { get; init; }
        public required IReadOnlyList<string> Fields { get; init; }

        // Which of the fields Anki sorts the note by. Anki stores that field's
        // value separately as `sfld`, which is how an already added word is
        // recognised without reading every note.
        public int SortFieldIndex { get; init; }
    }

    public sealed class AnkiDeck
    {
        public required long Id { get; init; }
        public required string Name { get; init; }
    }

    public interface IAnkiService
    {
        AnkiAvailability CheckAvailability();

        // True when the permission ends up granted, including when it already
        // was. False when the user refuses, which is a normal answer and not an
        // error.
        Task<bool> RequestPermissionAsync();

        // The note type cards are going into: the one chosen in Tankou, or
        // whichever Anki is currently adding with. Null when Anki cannot be
        // reached or will not say.
        Task<AnkiNoteType?> ReadNoteTypeAsync();

        // Everything to choose from on the mapping page.
        Task<IReadOnlyList<AnkiNoteType>> ReadNoteTypesAsync();
        Task<IReadOnlyList<AnkiDeck>> ReadDecksAsync();

        // Adds the card to whichever note type and deck Anki is currently on.
        Task<AnkiAddResult> AddNoteAsync(FlashCard card);
    }
}
