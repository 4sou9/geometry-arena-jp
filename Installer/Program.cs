using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace GeometryArenaJP.Installer
{
    /// <summary>
    /// One executable that installs or removes the Japanese mod. Everything it needs is embedded,
    /// so there is nothing to unzip, no runtime to install, and no path to type in.
    /// </summary>
    internal static class Program
    {
        private const string Title = "Geometry Arena 日本語化MOD";
        private const string InstallFlag = "--install";
        private const string UninstallFlag = "--uninstall";

        private static readonly string[] TranslationFiles = { "japanese.json", "scene_japanese.json" };
        private const string KeptSuffix = ".bak";

        private static bool pause;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = Title;

            bool chosenOnCommandLine = args.Contains(InstallFlag) || args.Contains(UninstallFlag);
            pause = !chosenOnCommandLine || args.Contains(Elevation.PauseFlag);

            try
            {
                if (args.Contains("--diagnose")) return Diagnose(args);

                string gameDir = ResolveGameDirectory(args, chosenOnCommandLine);
                if (gameDir == null) return Finish(2);

                bool uninstall = args.Contains(UninstallFlag);
                if (!chosenOnCommandLine) uninstall = AskUninstall(gameDir);

                if (IsGameRunning())
                {
                    Console.Error.WriteLine();
                    Console.Error.WriteLine("Geometry Arena が起動中です。ゲームを終了してから、もう一度実行してください。");
                    return Finish(1);
                }

                // Ask first, elevate second, so nobody has to answer the same question twice.
                if (!Elevation.CanWriteGameFiles(gameDir) && !args.Contains(Elevation.ElevatedFlag))
                {
                    Console.WriteLine();
                    Console.WriteLine("ゲームフォルダの書き換えに管理者権限が必要です。");
                    Console.WriteLine("続けるには、この後に出る確認画面で「はい」を選んでください。");
                    Elevation.Result elevated = Elevation.Relaunch(uninstall ? UninstallFlag : InstallFlag, gameDir);
                    if (elevated.Ran)
                    {
                        // The elevated window reported the result and waited; nothing to add here.
                        pause = false;
                        return elevated.ExitCode;
                    }
                    if (elevated.Unavailable)
                        Console.Error.WriteLine("このEXEを右クリックして「管理者として実行」でやり直してください。");
                    return Finish(elevated.ExitCode);
                }

                if (uninstall) Uninstall(gameDir);
                else Install(gameDir);

                return Finish(0);
            }
            catch (UnauthorizedAccessException e)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("ゲームフォルダに書き込めませんでした。");
                Console.Error.WriteLine("このEXEを右クリックして「管理者として実行」でやり直してください。");
                Console.Error.WriteLine("(" + e.Message + ")");
                return Finish(1);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("失敗しました: " + e.Message);
                return Finish(1);
            }
        }

        private static int Finish(int code)
        {
            if (pause)
            {
                Console.WriteLine();
                Console.WriteLine("Enterキーで閉じます。");
                Console.ReadLine();
            }
            return code;
        }

        private static string ResolveGameDirectory(string[] args, bool chosenOnCommandLine)
        {
            string given = args.FirstOrDefault(a => !a.StartsWith("--"));
            if (given != null)
            {
                string resolved = GameLocator.Interpret(given);
                if (resolved != null) return resolved;
                Console.Error.WriteLine("指定されたフォルダに Geometry Arena が見つかりません: " + given);
                return null;
            }

            string[] found = GameLocator.FindCandidates().ToArray();
            if (found.Length == 1)
            {
                Console.WriteLine("ゲームを検出しました:");
                Console.WriteLine("  " + found[0]);
                Console.WriteLine();
                return found[0];
            }

            if (found.Length > 1)
            {
                Console.WriteLine("ゲームが複数見つかりました。番号を選んでください:");
                for (int i = 0; i < found.Length; i++) Console.WriteLine($"  {i + 1}. {found[i]}");
                Console.Write("> ");
                string answer = Console.ReadLine();
                if (int.TryParse(answer, out int index) && index >= 1 && index <= found.Length)
                    return found[index - 1];
                Console.Error.WriteLine("番号が正しくありません。");
                return null;
            }

            if (chosenOnCommandLine)
            {
                Console.Error.WriteLine("Geometry Arena が見つかりませんでした。フォルダを引数で指定してください。");
                return null;
            }

            Console.WriteLine("Geometry Arena を自動で見つけられませんでした。");
            Console.WriteLine("Steamの「管理」→「ローカルファイルを閲覧」で開くフォルダを貼り付けてください。");
            Console.WriteLine("エクスプローラーからこの画面にフォルダをドラッグしても入力できます。");

            for (int attempt = 0; attempt < 3; attempt++)
            {
                Console.Write("> ");
                string typed = Console.ReadLine();
                if (typed == null) break;

                string resolved = GameLocator.Interpret(typed);
                if (resolved != null) return resolved;

                Console.Error.WriteLine("そこに Geometry Arena が見つかりません。もう一度どうぞ。");
            }
            return null;
        }

        /// <summary>Prints what the installer sees, so a bug report can start from facts.</summary>
        private static int Diagnose(string[] args)
        {
            pause = false;
            Console.WriteLine("administrator: " + Elevation.IsAdministrator());
            foreach (string line in GameLocator.DescribeSearch()) Console.WriteLine(line);

            string given = args.FirstOrDefault(a => !a.StartsWith("--"));
            string[] found = given != null
                ? new[] { GameLocator.Interpret(given) }.Where(d => d != null).ToArray()
                : GameLocator.FindCandidates().ToArray();
            if (found.Length == 0)
            {
                Console.WriteLine("game: not found");
                return 2;
            }

            foreach (string dir in found)
            {
                Console.WriteLine("game: " + dir);
                Console.WriteLine("  valid:     " + GameLocator.IsGameDirectory(dir));
                Console.WriteLine("  writable:  " + Elevation.CanWriteGameFiles(dir));
                Console.WriteLine("  installed: " + CodeInjector.IsInjected(Paths.In(dir, Paths.Assembly)));
            }
            return 0;
        }

        private static bool AskUninstall(string gameDir)
        {
            bool installed = CodeInjector.IsInjected(Paths.In(gameDir, Paths.Assembly));
            Console.WriteLine(installed ? "現在の状態: 導入済み" : "現在の状態: 未導入");
            Console.WriteLine();
            Console.WriteLine("  1. 日本語化を導入する");
            Console.WriteLine("  2. 元に戻す");
            Console.Write("> ");
            string answer = (Console.ReadLine() ?? "").Trim();
            if (answer == "2") return true;
            if (answer == "1" || answer.Length == 0) return false;

            throw new InvalidOperationException("1 か 2 を入力してください。");
        }

        private static void Install(string gameDir)
        {
            string assembly = Paths.In(gameDir, Paths.Assembly);
            string assets = Paths.In(gameDir, Paths.SharedAssets);

            Console.WriteLine("導入しています…");
            FileState assemblyState = CodeInjector.Inspect(assembly);
            FileState assetsState = FontPatcher.Inspect(assets);
            RequirePatchable(assembly, assemblyState);
            RequirePatchable(assets, assetsState);
            Backup(assembly, assemblyState);
            Backup(assets, assetsState);

            // Both patched files are built next to the originals first, so a failure on either one
            // leaves the game exactly as it was.
            byte[] mod = Resource("GeometryArenaJP.dll");
            string newAssembly = Paths.Temporary(assembly);
            string newAssets = Paths.Temporary(assets);
            try
            {
                CodeInjector.Inject(Paths.Backup(assembly), newAssembly, Path.GetDirectoryName(assembly), mod);
                FontPatcher.Patch(Paths.Backup(assets), newAssets,
                    Resource("NotoSansJP-GA-Regular.ttf"), Resource("NotoSansJP-GA-Bold.ttf"));

                // The loader goes in before the code that calls it.
                File.WriteAllBytes(Paths.In(gameDir, Paths.ModAssembly), mod);
                File.Move(newAssembly, assembly, true);
                Console.WriteLine("  ゲームコードにローダーを組み込みました");
                File.Move(newAssets, assets, true);
                Console.WriteLine("  フォントを Noto Sans JP に差し替えました");
            }
            finally
            {
                File.Delete(newAssembly);
                File.Delete(newAssets);
            }

            string modFolder = Paths.In(gameDir, Paths.ModFolder);
            Directory.CreateDirectory(modFolder);
            foreach (string name in TranslationFiles) WriteTranslation(Path.Combine(modFolder, name), Resource(name));
            Console.WriteLine("  翻訳データを書き出しました");

            Console.WriteLine();
            Console.WriteLine("完了しました。ゲームを起動すると日本語になります。");
            Console.WriteLine("訳文は " + Path.Combine(Paths.ModFolder, "japanese.json") + " を直接編集できます。");
        }

        /// <summary>The translation is meant to be edited by hand, so a differing file is kept aside.</summary>
        private static void WriteTranslation(string path, byte[] content)
        {
            if (File.Exists(path) && !File.ReadAllBytes(path).AsSpan().SequenceEqual(content))
            {
                string kept = path + KeptSuffix;
                File.Copy(path, kept, true);
                Console.WriteLine("  前の " + Path.GetFileName(path) + " を " + Path.GetFileName(kept) + " に残しました");
            }
            File.WriteAllBytes(path, content);
        }

        private static void Uninstall(string gameDir)
        {
            Console.WriteLine("元に戻しています…");
            string assembly = Paths.In(gameDir, Paths.Assembly);
            string assets = Paths.In(gameDir, Paths.SharedAssets);
            bool allOriginal = Restore(assembly, CodeInjector.Inspect(assembly));
            allOriginal &= Restore(assets, FontPatcher.Inspect(assets));

            // Game code that still calls the loader would crash without it.
            string modAssembly = Paths.In(gameDir, Paths.ModAssembly);
            if (File.Exists(modAssembly) && CodeInjector.Inspect(assembly) == FileState.Original) File.Delete(modAssembly);

            string modFolder = Paths.In(gameDir, Paths.ModFolder);
            if (Directory.Exists(modFolder))
            {
                foreach (string name in TranslationFiles.Concat(TranslationFiles.Select(n => n + KeptSuffix))
                             .Concat(new[] { "scene_dump.json", "dump.json" }))
                    File.Delete(Path.Combine(modFolder, name));
                if (!Directory.EnumerateFileSystemEntries(modFolder).Any()) Directory.Delete(modFolder);
            }

            Console.WriteLine();
            Console.WriteLine(allOriginal
                ? "元に戻しました。"
                : "元に戻せないファイルがありました。Steamの「ファイルの整合性を確認」で復元できます。");
        }

        /// <summary>
        /// Puts one file back and drops its backup. After a Steam update the file on disk is already
        /// the game's own and newer than the backup, so then only the backup goes. Returns whether
        /// the file is the original afterwards.
        /// </summary>
        private static bool Restore(string target, FileState state)
        {
            string backup = Paths.Backup(target);
            if (state == FileState.Patched && File.Exists(backup))
            {
                File.Copy(backup, target, true);
                Console.WriteLine("  " + Path.GetFileName(target) + " を復元しました");
                state = FileState.Original;
            }
            if (state != FileState.Original) return false;
            File.Delete(backup);
            return true;
        }

        private static void RequirePatchable(string path, FileState state)
        {
            if (state == FileState.Original) return;
            if (state == FileState.Patched && File.Exists(Paths.Backup(path))) return;
            throw new InvalidOperationException(
                Path.GetFileName(path) + (state == FileState.Patched
                    ? " の元のファイルが残っていません。"
                    : " が壊れているか、対応していないバージョンです。")
                + "Steamの「ファイルの整合性を確認」をしてから、もう一度実行してください。");
        }

        /// <summary>
        /// Every patch starts from the backup, so it has to match the installed game version. An
        /// original on disk is always at least as new as an earlier backup and replaces it.
        /// </summary>
        private static void Backup(string path, FileState state)
        {
            if (state != FileState.Original) return;
            string temporary = Paths.Temporary(path);
            File.Copy(path, temporary, true);
            File.Move(temporary, Paths.Backup(path), true);
        }

        private static bool IsGameRunning()
        {
            Process[] running = Process.GetProcessesByName("Geometry Arena");
            foreach (Process process in running) process.Dispose();
            return running.Length > 0;
        }

        private static byte[] Resource(string name)
        {
            Assembly self = typeof(Program).Assembly;
            using Stream stream = self.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException("Embedded resource missing: " + name);
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
