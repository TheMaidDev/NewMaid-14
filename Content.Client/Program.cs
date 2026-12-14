using Content.Maid.Common; // MAID resource roots
using Robust.Client;

namespace Content.Client
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            // MAID BEGIN resource roots
#if FULL_RELEASE
            ContentStart.Start(args);
#else
            ContentStart.StartLibrary(args, new GameControllerOptions { MountOptions = MaidResourceMounts.Dev() });
#endif
            // MAID END resource roots
        }
    }
}
