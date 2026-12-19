using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Robust.Packaging;
using Robust.Packaging.AssetProcessing;

namespace Content.ModuleSystem.Packaging;

/// <summary>
/// Packs the content resources: upstream Resources and the enabled modules' roots, after resource rules
/// (<see cref="ResourceLayout"/>). Dev runs mount the same layout through Content.ModuleSystem.Dev.
/// </summary>
internal static class ModuleResources
{
    /// <summary>
    /// Injects every file of the layout into <paramref name="pass"/>, skipping files whose top-level name (first path
    /// segment) is in <paramref name="ignoreSet"/>, as the engine's resource copy does. Replaces that copy for content.
    /// </summary>
    public static Task WriteResources(
        string contentDir,
        AssetPass pass,
        IReadOnlySet<string> ignoreSet,
        IPackageLogger logger,
        CancellationToken cancel)
    {
        var layout = ResourceLayout.Load(contentDir);
        foreach (var warning in layout.Warnings)
            logger.Warning(warning);

        foreach (var path in layout.Paths)
        {
            cancel.ThrowIfCancellationRequested();

            var relative = path[1..];
            var slash = relative.IndexOf('/');
            if (ignoreSet.Contains(slash < 0 ? relative : relative[..slash]))
                continue;

            layout.TryGetDiskPath(path, out var disk);
            pass.InjectFileFromDisk(relative, disk);
        }

        return Task.CompletedTask;
    }
}
