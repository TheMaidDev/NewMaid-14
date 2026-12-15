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
        var rules = ResourceRules.Load(ModuleDetection.FindRepoRoot(AppContext.BaseDirectory));
        ResourceFilter.Apply(Dependencies.Resolve<IResourceManager>(), rules, log);

        if (Dependencies.Resolve<INetManager>().IsClient)
            SandboxCheck.Run(Dependencies, log);
    }
}
