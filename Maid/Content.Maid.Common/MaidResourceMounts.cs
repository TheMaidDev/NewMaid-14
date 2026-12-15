using Content.ModuleSystem;
using Robust.Shared;

namespace Content.Maid.Common;

public static class MaidResourceMounts
{
    public static MountOptions Dev()
    {
        var options = new MountOptions();
#if !FULL_RELEASE
        // Relative to "bin/{AssemblyName}/".
        foreach (var module in ContentModules.Enabled)
        {
            options.DirMounts.Add("../../" + module.ResourcesDirectory);
        }
#endif
        return options;
    }
}
