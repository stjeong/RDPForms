using System;
using System.Diagnostics;
using System.IO;

namespace RDPForms.UI
{
    // Builds the command that opens a file's folder: "texp <folder>" when TinyExplorer is in the Start menu and
    // texp is on PATH, otherwise Windows Explorer.
    internal static class FolderOpener
    {
        const string TinyExplorer = "TinyExplorer";
        const string TexpCommand = "texp";

        // Explorer opens with the file selected; texp takes only folders.
        public static ProcessStartInfo ForFile(string path)
        {
            string folder = Path.GetDirectoryName(path);
            string texp = StartMenu.HasShortcut(TinyExplorer) ? StartMenu.FindOnPath(TexpCommand) : null;
            return texp != null
                ? TexpStartInfo(texp, folder)
                : new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"");
        }

        static ProcessStartInfo TexpStartInfo(string texp, string folder)
        {
            string extension = Path.GetExtension(texp);
            if (extension.Equals(".bat", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase))
            {
                // cmd strips the outer quotes; CreateNoWindow keeps the console from flashing.
                return new ProcessStartInfo("cmd.exe", $"/d /c \"\"{texp}\" \"{folder}\"\"") { CreateNoWindow = true };
            }

            return new ProcessStartInfo(texp) { ArgumentList = { folder } };
        }
    }
}
