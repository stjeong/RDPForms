using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RDPForms.UI
{
    // Finds the programs RDPForms works with: whether they are installed (in the Start menu) and where they run from.
    internal static class StartMenu
    {
        // Whether the user's or all users' Start menu programs (subfolders included) hold "<name>.lnk".
        public static bool HasShortcut(string name)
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
                    if (Directory.Exists(path) && Directory.EnumerateFiles(path, name + ".lnk", options).Any())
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

        // Looks a command up the way a console does: with PATH, and with PATHEXT when the name has no extension.
        public static string FindOnPath(string name)
        {
            const StringSplitOptions split = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
            string[] extensions = Path.HasExtension(name)
                ? new[] { "" }
                : (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD").Split(';', split);
            return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', split)
                .Select(folder => folder.Trim('"'))
                .Where(Path.IsPathFullyQualified)
                .SelectMany(folder => extensions.Select(extension => Path.Combine(folder, name + extension)))
                .FirstOrDefault(File.Exists);
        }
    }
}
