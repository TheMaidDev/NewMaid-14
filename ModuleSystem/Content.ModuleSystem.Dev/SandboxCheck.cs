using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Robust.Shared.ContentPack;
using Robust.Shared.IoC;
using Robust.Shared.Log;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// The dev client runs unsandboxed so it can load this module.
/// this runs the engine's sandbox check on every other loaded module instead,
/// with the same settings, and fails startup on a violation.
///     yes, we disabled engine check to recreate it via reflection :(
/// </summary>
internal static class SandboxCheck
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Run(IDependencyCollection deps, ISawmill log)
    {
        var modLoader = deps.Resolve<IModLoader>();

        // Integration tests use TestingModLoader and pass assemblies in directly; SandboxTest covers them.
        if (modLoader.GetType().FullName != "Robust.Shared.ContentPack.ModLoader")
            return;

        var res = deps.Resolve<IResourceManager>();
        var self = typeof(EntryPoint).Assembly;

        var modules = modLoader.LoadedModules
            .Where(a => a != self)
            .Select(a => (Name: a.GetName().Name!, Path: new ResPath($"/Assemblies/{a.GetName().Name}.dll")))
            .Where(m => res.ContentFileExists(m.Path))
            .ToList();

        if (modules.Count == 0)
            return;

        var sw = Stopwatch.StartNew();

        // Same checker the engine builds for sandboxed loading, with sandbox settings forced on.
        var checker = Method(modLoader, "MakeTypeChecker").Invoke(modLoader, null)!;
        SetProperty(checker, "VerifyIL", true);
        SetProperty(checker, "DisableTypeCheck", false);

        var resolver = (IDisposable) Method(checker, "CreateResolver").Invoke(checker, null)!;
        var check = checker.GetType().GetMethods(Instance)
                        .SingleOrDefault(m => m.Name == "CheckAssembly" &&
                                              m.GetParameters() is [{ ParameterType: var s }, { ParameterType: var r }] &&
                                              s == typeof(Stream) && r == resolver.GetType())
                    ?? throw Changed("AssemblyTypeChecker.CheckAssembly(Stream, Resolver)");

        var failed = new ConcurrentBag<string>();
        using (resolver)
        {
            Parallel.ForEach(modules, module =>
            {
                using var stream = new MemoryStream();
                using (var file = res.ContentFileRead(module.Path))
                    file.CopyTo(stream);

                stream.Position = 0;
                if (!(bool) check.Invoke(checker, [stream, resolver])!)
                    failed.Add(module.Name);
            });
        }

        if (!failed.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Sandbox check failed for {string.Join(", ", failed.Order())} (details above, logged by res.typecheck). " +
                "These modules would not load on a sandboxed (release) client.");
        }

        log.Info($"Sandbox check passed for {modules.Count} modules in {sw.ElapsedMilliseconds} ms.");
    }

    private static MethodInfo Method(object obj, string name)
    {
        return obj.GetType().GetMethod(name, Instance, Type.EmptyTypes) ?? throw Changed($"{obj.GetType().Name}.{name}()");
    }

    private static void SetProperty(object obj, string name, object value)
    {
        var property = obj.GetType().GetProperty(name, Instance) ?? throw Changed($"{obj.GetType().Name}.{name}");
        property.SetValue(obj, value);
    }

    private static Exception Changed(string member)
    {
        return new InvalidOperationException($"Content.ModuleSystem.Dev: engine member {member} not found; the engine changed, update SandboxCheck.");
    }
}
