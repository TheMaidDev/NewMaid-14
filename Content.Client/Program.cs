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
            // Unsandboxed so the dev-only Content.ModuleSystem.Dev module loads; it runs the sandbox check itself.
            ContentStart.StartLibrary(args, new GameControllerOptions { MountOptions = MaidResourceMounts.Dev(), Sandboxing = false });
#endif
            // MAID END resource roots
        }
    }
}
