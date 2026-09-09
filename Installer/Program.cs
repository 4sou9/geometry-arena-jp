using System;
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
            Backup(assembly);
            Backup(assets);

            byte[] mod = Resource("GeometryArenaJP.dll");
            CodeInjector.Inject(Paths.Backup(assembly), assembly, Path.GetDirectoryName(assembly), mod);
            File.WriteAllBytes(Paths.In(gameDir, Paths.ModAssembly), mod);
            Console.WriteLine("  ゲームコードにローダーを組み込みました");

            FontPatcher.Patch(Paths.Backup(assets), assets,
                Resource("NotoSansJP-GA-Regular.ttf"), Resource("NotoSansJP-GA-Bold.ttf"));
            Console.WriteLine("  フォントを Noto Sans JP に差し替えました");

            string modFolder = Paths.In(gameDir, Paths.ModFolder);
            Directory.CreateDirectory(modFolder);
            foreach (string name in new[] { "japanese.json", "scene_japanese.json" })
                File.WriteAllBytes(Path.Combine(modFolder, name), Resource(name));
            Console.WriteLine("  翻訳データを書き出しました");

            Console.WriteLine();
            Console.WriteLine("完了しました。ゲームを起動すると日本語になります。");
            Console.WriteLine("訳文は " + Path.Combine(Paths.ModFolder, "japanese.json") + " を直接編集できます。");
        }

        private static void Uninstall(string gameDir)
        {
            Console.WriteLine("元に戻しています…");
            int restored = 0;
            foreach (string relative in new[] { Paths.Assembly, Paths.SharedAssets })
            {
                string target = Paths.In(gameDir, relative);
                string backup = Paths.Backup(target);
                if (!File.Exists(backup)) continue;
                File.Copy(backup, target, true);
                File.Delete(backup);
                Console.WriteLine("  " + Path.GetFileName(target) + " を復元しました");
                restored++;
            }

            string modAssembly = Paths.In(gameDir, Paths.ModAssembly);
            if (File.Exists(modAssembly)) File.Delete(modAssembly);

            string modFolder = Paths.In(gameDir, Paths.ModFolder);
            if (Directory.Exists(modFolder))
            {
                foreach (string name in new[] { "japanese.json", "scene_japanese.json", "scene_dump.json", "dump.json" })
                {
                    string path = Path.Combine(modFolder, name);
                    if (File.Exists(path)) File.Delete(path);
                }
                if (!Directory.EnumerateFileSystemEntries(modFolder).Any()) Directory.Delete(modFolder);
            }

            Console.WriteLine();
            Console.WriteLine(restored > 0
                ? "元に戻しました。"
                : "バックアップが見つかりませんでした。Steamの「ファイルの整合性を確認」で復元できます。");
        }

        private static void Backup(string path)
        {
            string backup = Paths.Backup(path);
            if (File.Exists(backup)) return;
            File.Copy(path, backup);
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
