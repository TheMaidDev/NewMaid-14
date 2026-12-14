using Content.Maid.Common; // MAID resource roots
using Robust.Server;

namespace Content.Server
{
    internal static class Program
    {
        public static void Main(string[] args)
        {
#if FULL_RELEASE
            ContentStart.Start(args);
#else
            ContentStart.StartLibrary(args, new ServerOptions { MountOptions = MaidResourceMounts.Dev() });
#endif
        }
    }
}
