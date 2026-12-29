using Tankou.Core.Services;

namespace Tankou.Services
{
    // Gets MeCab's dictionary out of the app package and onto the filesystem,
    // once, and hands back the folder it put it in.
    //
    // The files ship as MauiAssets, which on Android means compressed entries
    // inside the app package. MeCab memory maps sys.dic, and there is nothing
    // to map inside a zip, so the dictionary has to become real files before it
    // can be opened at all. That unpack is the price of the memory mapping, and
    // the memory mapping is what keeps a 47MB dictionary off the heap.
    //
    // Roughly 50MB of copying, so it runs off the UI thread and reports
    // progress, and the tokenizer that follows is built once and kept.
    public static class DictionaryStore
    {
        // Fixed by LibNMeCab.IpaDicBin. MAUI's package file API can open a
        // known path but cannot list a folder, so the names are written out
        // here. If the package version changes, check this list still matches
        // what it ships.
        static readonly string[] Files =
        {
            "AUTHORS",
            "COPYING",
            "char.bin",
            "matrix.bin",
            "sys.dic",
            "unk.dic",
        };

        const string FolderName = "IpaDic";

        // Written last, inside the staging folder, so it only becomes visible
        // when the finished folder is moved into place. Its contents are the
        // version, so a package upgrade unpacks again instead of running on a
        // dictionary from the previous one.
        const string MarkerName = "unpacked.txt";
        const string Version = "LibNMeCab.IpaDicBin 0.10.0";

        static readonly SemaphoreSlim Gate = new(1, 1);
        static JapaneseTokenizer? tokenizer;

        // Never disposed on purpose. It lives as long as the app does, and the
        // mapping is released when the process ends.
        public static async Task<JapaneseTokenizer> GetTokenizerAsync(
            IProgress<string>? progress = null)
        {
            if (tokenizer != null)
            {
                return tokenizer;
            }

            await Gate.WaitAsync();
            try
            {
                // Checked again inside the gate: two callers can both have got
                // past the check above before either arrived here.
                if (tokenizer != null)
                {
                    return tokenizer;
                }

                // Off the UI thread as a whole. The copying itself is async,
                // but deleting a stale 50MB folder and memory mapping the
                // dictionary are not, and either would be felt on screen.
                // Progress is reported through IProgress, which hands back to
                // the thread the caller built it on.
                tokenizer = await Task.Run(async () =>
                {
                    string folder = await UnpackAsync(progress);
                    return new JapaneseTokenizer(folder);
                });

                return tokenizer;
            }
            finally
            {
                Gate.Release();
            }
        }

        static async Task<string> UnpackAsync(IProgress<string>? progress)
        {
            string target = Path.Combine(FileSystem.AppDataDirectory, FolderName);
            string marker = Path.Combine(target, MarkerName);

            if (File.Exists(marker)
                && File.ReadAllText(marker) == Version)
            {
                return target;
            }

            progress?.Report("Unpacking the dictionary. This happens once.");

            // Into a staging folder and moved at the end, so being killed
            // halfway through cannot leave a half written sys.dic that looks
            // finished. Anything left from a previous attempt goes first.
            string staging = target + ".unpacking";

            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, true);
            }

            Directory.CreateDirectory(staging);

            foreach (string name in Files)
            {
                using Stream source = await FileSystem.OpenAppPackageFileAsync(
                    $"{FolderName}/{name}");

                using FileStream destination = new(
                    Path.Combine(staging, name),
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true);

                await source.CopyToAsync(destination);
            }

            File.WriteAllText(Path.Combine(staging, MarkerName), Version);

            if (Directory.Exists(target))
            {
                Directory.Delete(target, true);
            }

            Directory.Move(staging, target);

            return target;
        }
    }
}
