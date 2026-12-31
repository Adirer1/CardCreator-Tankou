namespace Tankou.Services
{
    // Where cards go: which note type and which deck.
    //
    // Both default to **following AnkiDroid**, meaning Tankou uses whatever
    // note type you last added with and whichever deck you have selected. That
    // is the right default because it needs no setup and matches what you were
    // just doing in Anki. Pinning one here is for when Tankou should go
    // somewhere other than where you happen to be.
    //
    // They are separate choices and both matter. **The note type decides the
    // fields**, so it is what the mapping is about. **The deck decides where
    // the card is filed** for review and has no bearing on its contents.
    public static class TargetStore
    {
        const string NoteTypeKey = "target.noteTypeId";
        const string DeckKey = "target.deckId";

        // Zero means follow AnkiDroid. A real id is never zero, so there is no
        // separate flag to keep in step with it.
        public const long FollowAnki = 0;

        public static long NoteTypeId
        {
            get { return Preferences.Get(NoteTypeKey, FollowAnki); }
            set { Preferences.Set(NoteTypeKey, value); }
        }

        public static long DeckId
        {
            get { return Preferences.Get(DeckKey, FollowAnki); }
            set { Preferences.Set(DeckKey, value); }
        }
    }
}
