using System;
using System.IO;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Network;

[assembly: SkipIfSandboxed]

namespace Content.Maid.Dev;

public sealed class EntryPoint : GameShared
{
    public override void PreInit()
    {
        var log = Dependencies.Resolve<ILogManager>().GetSawmill("maid.dev");

        // PreInit runs after resources are mounted and before anything loads prototypes, textures or locale.
        var exclusions = MaidExclusions.Load(FindRepoRoot());
        ResourceFilter.Apply(Dependencies.Resolve<IResourceManager>(), exclusions, log);

        if (Dependencies.Resolve<INetManager>().IsClient)
            SandboxCheck.Run(Dependencies, log);
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SpaceStation14.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException(
            $"Content.Maid.Dev: no SpaceStation14.slnx above {AppContext.BaseDirectory}. " +
            "This module only works from a repository checkout.");
    }
}
