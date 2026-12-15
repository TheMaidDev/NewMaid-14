#nullable enable
using System.Linq;
using System.Reflection;
using Content.ModuleSystem;

namespace Content.IntegrationTests._Maid;

/// <summary>
/// Assemblies of the content modules built into the tests: every side of every enabled module
/// (<see cref="ContentModules.Enabled"/>, the same build-time list that decides the test project's references).
/// </summary>
internal static class MaidTestAssemblies
{
    public static readonly Assembly[] Shared = Load("Common", "Shared");

    public static readonly Assembly[] Dev = [typeof(global::Content.ModuleSystem.Dev.EntryPoint).Assembly];

    public static readonly Assembly[] Client = Load("Client");

    public static readonly Assembly[] Server = Load("Server");

    private static Assembly[] Load(params string[] sides)
    {
        return ContentModules.Enabled
            .SelectMany(module => module.Assemblies(sides))
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .ToArray();
    }
}
