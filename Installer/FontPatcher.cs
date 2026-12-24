using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GeometryArenaJP.Installer
{
    /// <summary>
    /// Swaps the two Source Han Sans CN faces embedded in sharedassets0.assets for Noto Sans JP.
    ///
    /// Both replacements keep the byte length they found, so nothing in the Unity asset file moves:
    /// the font data is padded with zeros, which a font file may carry after its last table, and the
    /// font name is exchanged for another name of exactly the same length. That turns what would be
    /// a full asset rewrite into two overwrites at known offsets.
    ///
    /// The name matters because it is the fallback Unity consults for glyphs the embedded face does
    /// not have. Noto Sans JP has every character the Japanese text needs, but not the simplified
    /// Chinese in the patch notes, which stay untranslated.
    /// </summary>
    internal static class FontPatcher
    {
        private const string OriginalFontName = "Source Han Sans CN";
        private const string FallbackFontName = "Microsoft YaHei UI";

        private const int MinFontBytes = 1_000_000;
        private const int MaxFontBytes = 32_000_000;

        private static readonly byte[] OpenTypeMagic = Encoding.ASCII.GetBytes("OTTO");

        /// <param name="regular">Replacement for the lighter of the two faces.</param>
        /// <param name="bold">Replacement for the heavier of the two faces.</param>
        public static void Patch(string source, string destination, byte[] regular, byte[] bold)
        {
            byte[] file = File.ReadAllBytes(source);

            List<(int Offset, int Length)> faces = FindFontData(file);
            if (faces.Count != 2)
                throw new InvalidOperationException(
                    $"Expected 2 embedded fonts in sharedassets0.assets, found {faces.Count}. " +
                    "This is probably a different game version.");

            // The game embeds Bold first and it is the larger file; pair by size rather than order.
            faces.Sort((a, b) => b.Length.CompareTo(a.Length));
            Write(file, faces[0], bold, "Bold");
            Write(file, faces[1], regular, "Regular");

            int renamed = ReplaceFontName(file);
            if (renamed != 2)
                throw new InvalidOperationException(
                    $"Expected 2 font name fields, found {renamed}. This is probably a different game version.");

            File.WriteAllBytes(destination, file);
        }

        /// <summary>Tells the game's own file from one this installer wrote, by the font names in it.</summary>
        public static FileState Inspect(string assets)
        {
            byte[] file;
            try
            {
                file = File.ReadAllBytes(assets);
            }
            catch (Exception)
            {
                return FileState.Unknown;
            }
            if (FindFontNames(file, OriginalFontName).Count == 2) return FileState.Original;
            if (FindFontNames(file, FallbackFontName).Count == 2) return FileState.Patched;
            return FileState.Unknown;
        }

        private static void Write(byte[] file, (int Offset, int Length) face, byte[] replacement, string label)
        {
            if (replacement.Length > face.Length)
                throw new InvalidOperationException(
                    $"The {label} replacement is {replacement.Length:N0} bytes but only {face.Length:N0} fit.");

            Buffer.BlockCopy(replacement, 0, file, face.Offset, replacement.Length);
            Array.Clear(file, face.Offset + replacement.Length, face.Length - replacement.Length);
        }

        /// <summary>
        /// Each embedded font is a byte array: a 32-bit length followed by an OpenType file.
        /// </summary>
        private static List<(int Offset, int Length)> FindFontData(byte[] file)
        {
            var found = new List<(int, int)>();
            for (int i = 4; i + OpenTypeMagic.Length <= file.Length; i++)
            {
                if (!Matches(file, i, OpenTypeMagic)) continue;
                int length = BitConverter.ToInt32(file, i - 4);
                if (length < MinFontBytes || length > MaxFontBytes) continue;
                if ((long)i + length > file.Length) continue;
                found.Add((i, length));
                i += length - 1;
            }
            return found;
        }

        /// <summary>Rewrites the font name field of each face, in place, keeping its length.</summary>
        private static int ReplaceFontName(byte[] file)
        {
            byte[] fallback = Encoding.UTF8.GetBytes(FallbackFontName);
            if (Encoding.UTF8.GetByteCount(OriginalFontName) != fallback.Length)
                throw new InvalidOperationException("The replacement font name must be the same length.");

            List<int> offsets = FindFontNames(file, OriginalFontName);
            foreach (int offset in offsets) Buffer.BlockCopy(fallback, 0, file, offset, fallback.Length);
            return offsets.Count;
        }

        /// <summary>Offsets of every font name field holding exactly this name.</summary>
        private static List<int> FindFontNames(byte[] file, string name)
        {
            byte[] pattern = Encoding.UTF8.GetBytes(name);
            var found = new List<int>();
            for (int i = 4; i + pattern.Length <= file.Length; i++)
            {
                if (!Matches(file, i, pattern)) continue;
                // A Unity string is a 32-bit length followed by its bytes; the same text also sits
                // inside the font files themselves, where no such length precedes it.
                if (BitConverter.ToInt32(file, i - 4) != pattern.Length) continue;
                found.Add(i);
                i += pattern.Length - 1;
            }
            return found;
        }

        private static bool Matches(byte[] file, int offset, byte[] pattern)
        {
            for (int i = 0; i < pattern.Length; i++)
                if (file[offset + i] != pattern[i]) return false;
            return true;
        }
    }
}
