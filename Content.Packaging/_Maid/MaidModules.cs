using Content.ModuleSystem;

namespace Content.Packaging._Maid;

/// <summary>Module projects and assemblies to package, from <see cref="ContentModules"/>.</summary>
public static class MaidModules
{
    public static string ClientLeaf(string contentDir)
    {
        return ContentModules.Top.Assembly("Client");
    }

    public static string ServerLeaf(string contentDir)
    {
        return ContentModules.Top.Assembly("Server");
    }

    public static string[] ClientAssemblies(string contentDir)
    {
        var list = new List<string> { ContentModules.Maid.Assembly("Common") };

        foreach (var module in ContentModules.Enabled)
        {
            list.Add(module.Assembly("Shared"));
            list.Add(module.Assembly("Client"));
        }

        return list.ToArray();
    }

    public static string ProjectPath(string assemblyName)
    {
        var module = ContentModules.All
            .Where(m => assemblyName.StartsWith(m.AssemblyPrefix))
            .MaxBy(m => m.AssemblyPrefix.Length)!;

        return module.ProjectPath(assemblyName[module.AssemblyPrefix.Length..]);
    }
}
