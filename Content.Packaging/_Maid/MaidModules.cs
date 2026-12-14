namespace Content.Packaging._Maid;

public static class MaidModules
{
    private const string PublicPrefix = "Content.Maid.";
    private const string PrivatePrefix = "Content.MaidPrivate.";

    public static bool PrivateEnabled(string contentDir)
    {
        return File.Exists(Path.Combine(contentDir, ProjectPath(PrivatePrefix + "Shared")));
    }

    public static string ClientLeaf(string contentDir)
    {
        return (PrivateEnabled(contentDir) ? PrivatePrefix : PublicPrefix) + "Client";
    }

    public static string ServerLeaf(string contentDir)
    {
        return (PrivateEnabled(contentDir) ? PrivatePrefix : PublicPrefix) + "Server";
    }

    public static string[] ClientAssemblies(string contentDir)
    {
        var list = new List<string>
        {
            PublicPrefix + "Common",
            PublicPrefix + "Shared",
            PublicPrefix + "Client",
        };

        if (PrivateEnabled(contentDir))
        {
            list.Add(PrivatePrefix + "Shared");
            list.Add(PrivatePrefix + "Client");
        }

        return list.ToArray();
    }

    public static string ProjectPath(string assemblyName)
    {
        var folder = assemblyName.StartsWith(PrivatePrefix) ? "MaidPrivate" : "Maid";
        return Path.Combine(folder, assemblyName, assemblyName + ".csproj");
    }
}
