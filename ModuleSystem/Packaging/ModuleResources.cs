using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Robust.Packaging;
using Robust.Packaging.AssetProcessing;
using Robust.Packaging.AssetProcessing.Passes;

namespace Content.ModuleSystem.Packaging;

/// <summary>
/// Packs the resource roots of the enabled modules into the same
/// resource tree as the upstream Resources folder. Dev runs mount them as separate roots instead
/// (see Content.Maid.Common.MaidResourceMounts).
/// </summary>
internal static class ModuleResources
{
    /// <summary>Resource roots of the enabled modules, after the upstream Resources folder.</summary>
    public static List<string> ExtraRoots(string contentDir)
    {
        return ContentModules.Enabled
            .Select(module => Path.Combine(contentDir, module.ResourcesDirectory))
            .ToList();
    }

    /// <summary>
    /// Pass that drops every resource excluded by the modules' resources.yaml, from every root.
    /// Dev runs and tests hide the same files through Content.ModuleSystem.Dev.
    /// </summary>
    public static AssetPassFilterDrop ExclusionPass(string contentDir)
    {
        var rules = ResourceRules.Load(contentDir);
        return new AssetPassFilterDrop(file => rules.IsExcluded(file.Path)) { Name = "ModuleExclusionsPass" };
    }

    /// <summary>
    /// Copies every extra root into <paramref name="pass"/>, skipping the same top-level names as the main copy.
    /// Throws if a file path exists in more than one root: in dev the first mounted root silently wins,
    /// so a packaged build could differ from what was tested.
    /// </summary>
    public static async Task WriteExtraResources(
        string contentDir,
        AssetPass pass,
        IReadOnlySet<string> ignoreSet,
        CancellationToken cancel)
    {
        var roots = new List<string> { Path.Combine(contentDir, "Resources") };
        roots.AddRange(ExtraRoots(contentDir));

        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new List<string>();

        foreach (var root in roots)
        {
            foreach (var relPath in EnumerateFiles(root, ignoreSet))
            {
                if (owners.TryGetValue(relPath, out var owner))
                    conflicts.Add($"/{relPath} exists in both {owner} and {root}");
                else
                    owners[relPath] = root;

                if (conflicts.Count > 100)
                    goto stop;
            }
        }

        stop:
        if (conflicts.Count > 0)
        {
            throw new InvalidOperationException(
                $"Resource roots must not contain the same path ({conflicts.Count} found):\n" +
                string.Join("\n", conflicts));
        }

        foreach (var root in ExtraRoots(contentDir))
        {
            if (Directory.Exists(root))
                await RobustSharedPackaging.DoResourceCopy(root, pass, ignoreSet, cancel: cancel);
        }
    }

    private static IEnumerable<string> EnumerateFiles(string root, IReadOnlySet<string> ignoreSet)
    {
        if (!Directory.Exists(root))
            yield break;

        foreach (var entry in Directory.EnumerateFileSystemEntries(root))
        {
            if (ignoreSet.Contains(Path.GetFileName(entry)))
                continue;

            var files = Directory.Exists(entry)
                ? Directory.EnumerateFiles(entry, "*", SearchOption.AllDirectories)
                : [entry];

            foreach (var file in files)
                yield return Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
        }
    }
}
