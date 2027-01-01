using Tankou.Core.Services;

namespace Tankou.Services
{
    // Remembers which card part goes in which field, per note type.
    //
    // **Per note type, not per deck.** The note type is what owns the fields,
    // so someone reviewing with Kaishi and mining into a different note type
    // sets each once and Tankou remembers both.
    public static class MappingStore
    {
        // v2 because the saved format changed from a positional list to
        // name=part pairs. The prefix is bumped rather than the old data being
        // migrated: a positional save cannot be read back safely, since the
        // field order it was written against is exactly what is not known any
        // more. Anyone who had saved a mapping gets the guess again.
        const string KeyPrefix = "mapping.v2.noteType.";
        const string IntroducedKey = "mapping.introduced";

        // False until the user has been shown the mapping once. Drives the
        // first launch visit to the mapping page, and the wording on it.
        public static bool HasBeenIntroduced
        {
            get { return Preferences.Get(IntroducedKey, false); }
            set { Preferences.Set(IntroducedKey, value); }
        }

        // The saved mapping for this note type, or the best guess from its
        // field names when there is none. The caller cannot tell the two
        // apart, which is the point: a first visit arrives already filled in.
        public static CardPart[] For(AnkiNoteType noteType)
        {
            string? saved = Preferences.Get(Key(noteType.Id), null);

            if (string.IsNullOrEmpty(saved))
            {
                return FieldMapping.Guess(noteType.Fields);
            }

            return FieldMapping.Parse(saved, noteType.Fields);
        }

        public static void Save(
            AnkiNoteType noteType,
            IReadOnlyList<CardPart> mapping)
        {
            Preferences.Set(
                Key(noteType.Id),
                FieldMapping.Serialise(noteType.Fields, mapping));
        }

        // Keyed by id rather than name, so renaming a note type in Anki does
        // not lose the mapping.
        static string Key(long noteTypeId)
        {
            return KeyPrefix + noteTypeId;
        }
    }
}
