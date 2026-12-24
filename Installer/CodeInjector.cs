using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace GeometryArenaJP.Installer
{
    /// <summary>
    /// Adds three calls into Assembly-CSharp so the mod gets a chance to run. Every patch is built
    /// from the untouched backup, so running the installer twice never stacks injections.
    /// </summary>
    internal static class CodeInjector
    {
        /// <summary>(game type, game method, loader method called with `this`, inject before the final ret?)</summary>
        private static readonly (string Type, string Method, string Hook, bool AtEnd)[] Injections =
        {
            ("AssetManager", "Awake", "Init", false),
            ("Panel_WordsFromDeveloper", "UpdateLanguage", "OnDeveloperPanel", true),
            ("MainCanvas", "Start", "OnMainCanvas", true),
        };

        public static void Inject(string source, string destination, string managedDir, byte[] modAssembly)
        {
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(managedDir);
            var parameters = new ReaderParameters { AssemblyResolver = resolver };

            using var modStream = new MemoryStream(modAssembly);
            using AssemblyDefinition mod = AssemblyDefinition.ReadAssembly(modStream, parameters);
            TypeDefinition loader = mod.MainModule.GetType("GeometryArenaJP.Loader")
                ?? throw new InvalidOperationException("GeometryArenaJP.Loader is missing from the embedded mod.");

            using AssemblyDefinition game = AssemblyDefinition.ReadAssembly(source, parameters);

            foreach (var injection in Injections)
            {
                MethodDefinition hook = loader.Methods
                    .FirstOrDefault(m => m.Name == injection.Hook && m.Parameters.Count == 1)
                    ?? throw new InvalidOperationException($"Loader.{injection.Hook}(object) is missing.");

                TypeDefinition type = game.MainModule.GetType(injection.Type)
                    ?? throw new InvalidOperationException(
                        $"{injection.Type} was not found. This is probably a different game version.");

                MethodDefinition method = type.Methods
                    .FirstOrDefault(m => m.Name == injection.Method && m.Parameters.Count == 0)
                    ?? throw new InvalidOperationException(
                        $"{injection.Type}.{injection.Method} was not found. This is probably a different game version.");

                MethodReference call = game.MainModule.ImportReference(hook);
                ILProcessor il = method.Body.GetILProcessor();
                // Injecting before the final `ret` is safe here only because these methods have a
                // single exit; a branch to that ret would otherwise skip straight past the call.
                Instruction anchor = injection.AtEnd
                    ? method.Body.Instructions[method.Body.Instructions.Count - 1]
                    : method.Body.Instructions[0];
                il.InsertBefore(anchor, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(anchor, il.Create(OpCodes.Call, call));
            }

            game.Write(destination);
        }

        /// <summary>True if the assembly already carries our injected calls.</summary>
        public static bool IsInjected(string assembly) => Inspect(assembly) == FileState.Patched;

        public static FileState Inspect(string assembly)
        {
            try
            {
                using AssemblyDefinition game = AssemblyDefinition.ReadAssembly(assembly);
                return game.MainModule.AssemblyReferences.Any(r => r.Name == "GeometryArenaJP")
                    ? FileState.Patched
                    : FileState.Original;
            }
            catch (Exception)
            {
                return FileState.Unknown;
            }
        }
    }
}
