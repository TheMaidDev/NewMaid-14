using System.Linq;

namespace Content.ModuleSystem.Packaging;

/// Module projects and assemblies to package.
internal static class ModulePackaging
{
    /// Building the top module builds every other module and upstream content with it.
    public static string ClientProject => ContentModules.Top.ProjectPath("Client");

    public static string ServerProject => ContentModules.Top.ProjectPath("Server");

    /// Assembly whose deps.json lists everything the server needs.
    public static string ServerAssembly => ContentModules.Top.Assembly("Server");

    public static string[] ClientAssemblies => ContentModules.Enabled
        .SelectMany(module => module.Assemblies("Common", "Shared", "Client"))
        .ToArray();
}
