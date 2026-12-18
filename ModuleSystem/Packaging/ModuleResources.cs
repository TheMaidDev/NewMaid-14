using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Robust.Packaging;
using Robust.Packaging.AssetProcessing;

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
    /// Adds a pass that applies the modules' resources.yaml to every file coming out of <paramref name="input"/>,
    /// before <paramref name="before"/>: drops excluded files and moves moved ones.
    /// Dev runs and tests apply the same rules through Content.ModuleSystem.Dev.
    /// </summary>
    public static AssetPass RulesPass(string contentDir, AssetPass input, AssetPass before)
    {
        var pass = new RulesAssetPass(ResourceRules.Load(contentDir), input) { Name = "ModuleResourceRulesPass" };
        pass.AddDependency(input).AddBefore(before);
        return pass;
    }

    /// <summary>
    /// A pass only receives files from its dependencies and sends to its dependents, and this one sits beside the
    /// other consumers of the input. So a moved file is injected into the input again under its new path, and
    /// passed through when it comes back.
    /// </summary>
    private sealed class RulesAssetPass(ResourceRules rules, AssetPass input) : AssetPass
    {
        private readonly HashSet<AssetFile> _moved = new(ReferenceEqualityComparer.Instance);

        protected override AssetFileAcceptResult AcceptFile(AssetFile file)
        {
            if (rules.IsEmpty)
                return AssetFileAcceptResult.Pass;

            lock (_moved)
            {
                if (_moved.Remove(file))
                    return AssetFileAcceptResult.Pass;
            }

            // Asset paths have no leading slash.
            var mapped = rules.Map(file.Path)?[1..];
            if (mapped == file.Path)
                return AssetFileAcceptResult.Pass;

            // Dropped files are just not sent on.
            if (mapped != null)
            {
                AssetFile moved = file switch
                {
                    AssetFileDisk disk => new AssetFileDisk(mapped, disk.DiskPath),
                    AssetFileMemory memory => new AssetFileMemory(mapped, memory.Memory),
                    _ => throw new ArgumentOutOfRangeException(nameof(file), file.GetType(), "Unknown asset file type."),
                };

                lock (_moved)
                {
                    _moved.Add(moved);
                }

                input.InjectFile(moved);
            }

            return AssetFileAcceptResult.Consumed;
        }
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
