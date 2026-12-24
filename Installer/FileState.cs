namespace GeometryArenaJP.Installer
{
    /// <summary>What a game file on disk currently is, judged from its contents.</summary>
    internal enum FileState
    {
        /// <summary>The game's own file: never patched, or put back by a Steam update or verify.</summary>
        Original,

        /// <summary>Written by this installer.</summary>
        Patched,

        /// <summary>Damaged, or from a game version this installer does not know.</summary>
        Unknown,
    }
}
