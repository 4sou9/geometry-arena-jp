using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;

namespace GeometryArenaJP.Installer
{
    /// <summary>
    /// Most people keep Steam under C:\Program Files (x86), where the game files may need
    /// administrator rights to change. Rather than tell them to start over with a right-click, the
    /// installer asks the question it needs answered first, then relaunches itself elevated to do
    /// the work. Whether elevation is needed is decided by trying to write, because the Steam
    /// installer often widens the permissions on its own folder.
    /// </summary>
    internal static class Elevation
    {
        public const string ElevatedFlag = "--elevated";
        public const string PauseFlag = "--pause";

        /// <summary>The exit code Windows reports when someone dismisses the UAC prompt.</summary>
        private const int UserCancelled = 1223;

        public static bool IsAdministrator()
        {
            try
            {
                using WindowsIdentity identity = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>True when every file the installer edits can be written as we are now.</summary>
        public static bool CanWriteGameFiles(string gameDir)
        {
            foreach (string relative in new[] { Paths.Assembly, Paths.SharedAssets })
            {
                string directory = Path.GetDirectoryName(Paths.In(gameDir, relative));
                if (!CanWriteInto(directory)) return false;
            }
            return CanWriteInto(gameDir);
        }

        private static bool CanWriteInto(string directory)
        {
            string probe = Path.Combine(directory, ".jp-write-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (File.Create(probe)) { }
                File.Delete(probe);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>What came of asking Windows to run us again with administrator rights.</summary>
        internal readonly struct Result
        {
            /// <summary>The elevated run happened, and reported its own outcome in its own window.</summary>
            public bool Ran { get; }

            public int ExitCode { get; }

            /// <summary>Nothing ran, and the caller should explain how to do it by hand.</summary>
            public bool Unavailable { get; }

            private Result(bool ran, int exitCode, bool unavailable)
            {
                Ran = ran;
                ExitCode = exitCode;
                Unavailable = unavailable;
            }

            public static Result Completed(int exitCode) => new Result(true, exitCode, false);
            public static Result Refused() => new Result(false, 1, false);
            public static Result CouldNotStart() => new Result(false, 1, true);
        }

        /// <summary>Runs this same executable again, elevated, to carry out one already-chosen action.</summary>
        public static Result Relaunch(string action, string gameDir)
        {
            string exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return Result.CouldNotStart();

            var start = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = true,
                Verb = "runas",
            };
            foreach (string argument in new[] { action, gameDir, PauseFlag, ElevatedFlag })
                start.ArgumentList.Add(argument);

            try
            {
                using Process process = Process.Start(start);
                if (process == null) return Result.CouldNotStart();
                process.WaitForExit();
                return Result.Completed(process.ExitCode);
            }
            catch (Win32Exception e) when (e.NativeErrorCode == UserCancelled)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("管理者権限の許可が出なかったため、中止しました。");
                Console.Error.WriteLine("ゲームが " + gameDir + " にあるため、書き換えに管理者権限が要ります。");
                return Result.Refused();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("管理者権限での再実行に失敗しました: " + e.Message);
                return Result.CouldNotStart();
            }
        }
    }
}
