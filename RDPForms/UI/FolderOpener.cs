using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RDPForms.UI
{
    // Builds the command that opens a file's folder: "texp <folder>" when TinyExplorer is in the Start menu and
    // texp is on PATH, otherwise Windows Explorer.
    internal static class FolderOpener
    {
        const string ShortcutName = "TinyExplorer.lnk";
        const string TexpCommand = "texp";

        // Explorer opens with the file selected; texp takes only folders.
        public static ProcessStartInfo ForFile(string path)
        {
            string folder = Path.GetDirectoryName(path);
            string texp = IsTinyExplorerRegistered() ? FindOnPath(TexpCommand) : null;
            return texp != null
                ? TexpStartInfo(texp, folder)
                : new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"");
        }

        static bool IsTinyExplorerRegistered()
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MatchCasing = MatchCasing.CaseInsensitive,
            };
            foreach (var folder in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
            {
                string path = Environment.GetFolderPath(folder);
                try
                {
                    if (Directory.Exists(path) && Directory.EnumerateFiles(path, ShortcutName, options).Any())
                    {
                        return true;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Debug.WriteLine("Start menu search failed: " + ex.Message);
                }
            }

            return false;
        }

        // Looks a command up the way a console does, with PATH and PATHEXT.
        static string FindOnPath(string name)
        {
            const StringSplitOptions split = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
            string[] extensions = (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD").Split(';', split);
            string[] folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', split);
            return folders
                .SelectMany(folder => extensions.Select(extension => Path.Combine(folder.Trim('"'), name + extension)))
                .FirstOrDefault(File.Exists);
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
