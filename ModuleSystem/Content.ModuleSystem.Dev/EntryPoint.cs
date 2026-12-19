using System;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Network;

[assembly: SkipIfSandboxed]

namespace Content.ModuleSystem.Dev;

public sealed class EntryPoint : GameShared
{
    public override void PreInit()
    {
        var log = Dependencies.Resolve<ILogManager>().GetSawmill("modules.dev");

        // PreInit runs after resources are mounted and before anything loads prototypes, textures or locale.
        ResourceFilter.Apply(Dependencies.Resolve<IResourceManager>(), ModuleDetection.FindRepoRoot(AppContext.BaseDirectory), log);

        if (Dependencies.Resolve<INetManager>().IsClient)
            SandboxCheck.Run(Dependencies, log);
    }
}
