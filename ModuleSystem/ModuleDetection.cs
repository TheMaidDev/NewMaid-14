using System;
using System.IO;

namespace Content.ModuleSystem;

/// Finds the repository checkout. Which modules exist is decided at build time (<see cref="ContentModules.Enabled"/>).
/// <remarks>
/// Not sandboxed
/// </remarks>
internal static class ModuleDetection
{
    /// The repository root: the first folder above <paramref name="start"/> holding <c>SpaceStation14.slnx</c>.
    public static string FindRepoRoot(string start)
    {
        for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SpaceStation14.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException($"No SpaceStation14.slnx above {start}; this only works from a repository checkout.");
    }
}
