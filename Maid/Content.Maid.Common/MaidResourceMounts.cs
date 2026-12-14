using Robust.Shared;

namespace Content.Maid.Common;

public static class MaidResourceMounts
{
    public static MountOptions Dev()
    {
        var options = new MountOptions(); // From "bin/{AssemblyName}/"
#if !FULL_RELEASE
        options.DirMounts.Add("../../Maid/Resources");
#if MAID_PRIVATE
        options.DirMounts.Add("../../MaidPrivate/Resources");
#endif
#endif
        return options;
    }
}
