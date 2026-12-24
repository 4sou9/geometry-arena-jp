using System.IO;

namespace GeometryArenaJP.Installer
{
    /// <summary>Every path the installer touches, relative to the game directory.</summary>
    internal static class Paths
    {
        public const string DataFolder = "Geometry Arena_Data";
        public const string ModFolder = "JapaneseMod";
        public const string ModAssemblyName = "GeometryArenaJP.dll";
        public const string BackupSuffix = ".jpbak";

        public static readonly string Assembly =
            Path.Combine(DataFolder, "Managed", "Assembly-CSharp.dll");

        public static readonly string SharedAssets =
            Path.Combine(DataFolder, "sharedassets0.assets");

        public static readonly string ModAssembly =
            Path.Combine(DataFolder, "Managed", ModAssemblyName);

        public static string In(string gameDir, string relative) => Path.Combine(gameDir, relative);

        public static string Backup(string path) => path + BackupSuffix;

        /// <summary>Where a file is built before it replaces the real one.</summary>
        public static string Temporary(string path) => path + ".jptmp";
    }
}
