using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GeometryArenaJP.Installer
{
    /// <summary>
    /// Finds the game so the person running this does not have to paste a path.
    ///
    /// Steam can be installed anywhere and can keep game libraries on any drive, so nothing here
    /// assumes a location. Steam's own registry key gives its install path, its library list gives
    /// every drive it stores games on, and the app manifest in each library gives the folder name.
    /// Every step falls back to a broader one, ending at simply looking for the executable.
    /// </summary>
    internal static class GameLocator
    {
        public const string SteamAppId = "1255650";
        private const string ExecutableName = "Geometry Arena.exe";
        private const string DefaultInstallDir = "Geometry Arena";

        /// <summary>True when the directory really is a Geometry Arena install.</summary>
        public static bool IsGameDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return false;
            try
            {
                return File.Exists(Path.Combine(directory, ExecutableName))
                    && File.Exists(Path.Combine(directory, Paths.Assembly));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Interprets whatever someone typed or dropped on the installer: the game folder, the
        /// executable inside it, or a folder somewhere below it.
        /// </summary>
        public static string Interpret(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string path = input.Trim().Trim('"');

            if (File.Exists(path)) path = Path.GetDirectoryName(path);
            if (!Directory.Exists(path)) return null;

            for (int depth = 0; depth < 4 && path != null; depth++)
            {
                if (IsGameDirectory(path))
                    return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
                path = Path.GetDirectoryName(path);
            }
            return null;
        }

        public static IEnumerable<string> FindCandidates()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string candidate in Search())
            {
                if (candidate == null) continue;
                string full;
                try
                {
                    full = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar);
                }
                catch (Exception)
                {
                    continue;
                }
                if (seen.Add(full) && IsGameDirectory(full)) yield return full;
            }
        }

        private static IEnumerable<string> Search()
        {
            // Dropping the installer into the game folder should be enough on its own.
            foreach (string candidate in NearInstaller()) yield return candidate;

            foreach (string library in SteamLibraries())
            {
                string steamapps = Path.Combine(library, "steamapps");
                if (!Directory.Exists(steamapps)) continue;

                // The manifest names the folder Steam actually used.
                string fromManifest = InstallDirFromManifest(steamapps);
                if (fromManifest != null) yield return Path.Combine(steamapps, "common", fromManifest);

                yield return Path.Combine(steamapps, "common", DefaultInstallDir);

                // Last resort within a library: someone renamed the folder by hand.
                foreach (string directory in SafeDirectories(Path.Combine(steamapps, "common")))
                    yield return directory;
            }
        }

        private static IEnumerable<string> NearInstaller()
        {
            string path;
            try
            {
                path = Path.GetDirectoryName(Environment.ProcessPath);
            }
            catch (Exception)
            {
                yield break;
            }

            for (int depth = 0; depth < 3 && path != null; depth++)
            {
                yield return path;
                path = Path.GetDirectoryName(path);
            }
        }

        /// <summary>Reads installdir out of appmanifest_&lt;appid&gt;.acf, if Steam wrote one.</summary>
        private static string InstallDirFromManifest(string steamapps)
        {
            string manifest = Path.Combine(steamapps, $"appmanifest_{SteamAppId}.acf");
            string text = ReadAllText(manifest);
            if (text == null) return null;

            Match match = Regex.Match(text, "\"installdir\"\\s*\"([^\"]+)\"");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static IEnumerable<string> SteamLibraries()
        {
            string steam = SteamPath();
            if (steam == null) yield break;
            yield return steam;

            // Steam has moved this file and changed its shape over the years, so read both places.
            foreach (string relative in new[]
                     {
                         Path.Combine("steamapps", "libraryfolders.vdf"),
                         Path.Combine("config", "libraryfolders.vdf"),
                     })
            {
                string text = ReadAllText(Path.Combine(steam, relative));
                if (text == null) continue;
                foreach (string path in ParseLibraryPaths(text))
                    if (Directory.Exists(path)) yield return path;
            }
        }

        /// <summary>
        /// Pulls library paths out of libraryfolders.vdf. Current Steam writes a block per library
        /// with a "path" key; older versions wrote the path directly against a numbered key.
        /// </summary>
        public static IEnumerable<string> ParseLibraryPaths(string vdf)
        {
            foreach (Match match in Regex.Matches(vdf, "\"path\"\\s*\"([^\"]+)\""))
                yield return Unescape(match.Groups[1].Value);

            // Kept to one line, so a numbered key that opens a block cannot swallow the key after it.
            foreach (Match match in Regex.Matches(vdf, "^[^\\S\\r\\n]*\"\\d+\"[^\\S\\r\\n]*\"([^\"]+)\"", RegexOptions.Multiline))
                yield return Unescape(match.Groups[1].Value);
        }

        private static string Unescape(string path) => path.Replace("\\\\", "\\");

        private static string SteamPath()
        {
            foreach (var (hive, key, value) in new[]
                     {
                         (RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                         (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                         (RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"),
                     })
            {
                try
                {
                    using RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                    using RegistryKey subKey = root.OpenSubKey(key);
                    if (subKey?.GetValue(value) is string path && Directory.Exists(path)) return path;
                }
                catch (Exception)
                {
                    // An unreadable key just means we fall through to the next candidate.
                }
            }
            return null;
        }

        private static IEnumerable<string> SafeDirectories(string parent)
        {
            try
            {
                return Directory.EnumerateDirectories(parent);
            }
            catch (Exception)
            {
                return Enumerable.Empty<string>();
            }
        }

        private static string ReadAllText(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Where the search looked, for the diagnostic output.</summary>
        public static IEnumerable<string> DescribeSearch()
        {
            string steam = SteamPath();
            yield return "steam: " + (steam ?? "not found in the registry");
            if (steam == null) yield break;
            foreach (string library in SteamLibraries().Distinct(StringComparer.OrdinalIgnoreCase))
                yield return "library: " + library;
        }
    }
}
