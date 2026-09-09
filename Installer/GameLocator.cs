using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GeometryArenaJP.Installer
{
    /// <summary>Finds the game so the person running this does not have to paste a path.</summary>
    internal static class GameLocator
    {
        private const string InstallDir = "Geometry Arena";
        private const string AppId = "1255650";

        /// <summary>True when the directory really is a Geometry Arena install.</summary>
        public static bool IsGameDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return false;
            return File.Exists(Path.Combine(directory, "Geometry Arena.exe"))
                && File.Exists(Path.Combine(directory, Paths.Assembly));
        }

        public static IEnumerable<string> FindCandidates()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string library in SteamLibraries())
            {
                string candidate = Path.Combine(library, "steamapps", "common", InstallDir);
                if (seen.Add(candidate) && IsGameDirectory(candidate)) yield return candidate;
            }
        }

        private static IEnumerable<string> SteamLibraries()
        {
            string steam = SteamPath();
            if (steam == null) yield break;
            yield return steam;

            // libraryfolders.vdf lists every drive the user has added a Steam library on.
            string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf)) yield break;

            string text;
            try
            {
                text = File.ReadAllText(vdf);
            }
            catch (IOException)
            {
                yield break;
            }

            foreach (Match match in Regex.Matches(text, "\"path\"\\s*\"([^\"]+)\""))
            {
                string path = match.Groups[1].Value.Replace("\\\\", "\\");
                if (Directory.Exists(path)) yield return path;
            }
        }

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
                    // An unreadable registry key just means we fall through to the next candidate.
                }
            }
            return null;
        }

        /// <summary>Only used in messages, to explain which game this installer is for.</summary>
        public static string SteamAppId => AppId;
    }
}
