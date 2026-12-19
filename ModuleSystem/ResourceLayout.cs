#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Content.ModuleSystem;

/// <summary>
/// The resource tree a Maid build serves: every file of the content roots (upstream Resources and each enabled
/// module's Resources) after the resource rules, as VFS path to disk path. Packaging writes exactly these files,
/// and dev runs and tests mount them as one content root (Content.ModuleSystem.Dev), so both serve the same tree.
/// VFS paths are rooted, with '/' separators.
/// </summary>
internal sealed class ResourceLayout
{
    private const int MaxReportedConflicts = 100;

    private readonly Dictionary<string, string> _files;

    // VFS paths, sorted ordinally: all files inside a folder are one contiguous range.
    private readonly string[] _paths;

    /// Problems that don't stop loading: rules that match nothing.
    public IReadOnlyList<string> Warnings { get; }

    public IReadOnlyList<string> Paths => _paths;

    private ResourceLayout(Dictionary<string, string> files, List<string> warnings)
    {
        _files = files;
        _paths = files.Keys.ToArray();
        Array.Sort(_paths, StringComparer.Ordinal);
        Warnings = warnings;
    }

    /// <summary>Disk folders of the content roots, in mount order: upstream Resources, then enabled modules.</summary>
    public static List<string> RootDirectories(string repoRoot)
    {
        var roots = new List<string> { Path.Combine(repoRoot, "Resources") };
        roots.AddRange(ContentModules.Enabled.Select(module => Path.Combine(repoRoot, module.ResourcesDirectory)));
        return roots.Select(root => Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))).ToList();
    }

    /// <summary>Reads the content roots and the resource rules of the checkout at <paramref name="repoRoot"/>.</summary>
    public static ResourceLayout Load(string repoRoot)
    {
        var roots = RootDirectories(repoRoot).Select(root => (root, EnumerateDisk(root)));
        return Build(roots, ResourceRules.Load(repoRoot));
    }

    /// <summary>
    /// Builds the layout from each root's disk folder and its files as VFS paths.
    /// Throws <see cref="InvalidOperationException"/> if a path (case-insensitive) exists in more than one root:
    /// which one wins would depend on mount order, so roots must never overlap; rules are the way to replace files.
    /// </summary>
    public static ResourceLayout Build(IEnumerable<(string Root, IEnumerable<string> Files)> roots, ResourceRules rules)
    {
        var raw = new Dictionary<string, string>(StringComparer.Ordinal);
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new List<string>();

        foreach (var (root, rootFiles) in roots)
        {
            foreach (var path in rootFiles)
            {
                if (owners.TryGetValue(path, out var owner))
                {
                    if (conflicts.Count < MaxReportedConflicts)
                        conflicts.Add($"{path} exists in both {owner} and {root}");
                    continue;
                }

                owners[path] = root;
                raw[path] = Path.Combine(root, path[1..]);
            }
        }

        if (conflicts.Count > 0)
        {
            throw new InvalidOperationException(
                $"Resource roots must not contain the same path ({conflicts.Count} found):\n" +
                string.Join("\n", conflicts));
        }

        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, disk) in raw)
        {
            foreach (var target in rules.Targets(path, raw.ContainsKey))
            {
                files[target] = disk;
            }
        }

        var warnings = new List<string>();
        foreach (var excluded in rules.Exclusions)
        {
            if (!raw.Keys.Any(path => ResourceRules.IsUnder(path, excluded)))
                warnings.Add($"Exclusion {excluded} matches no resource.");
        }

        foreach (var map in rules.Mappings)
        {
            if (!raw.Keys.Any(path => ResourceRules.IsUnder(path, map.From)))
                warnings.Add($"Mapping {map.To}: {map.From} ({map.Kind}) matches no resource.");
        }

        return new ResourceLayout(files, warnings);
    }

    public bool Contains(string path)
    {
        return _files.ContainsKey(path);
    }

    public bool TryGetDiskPath(string path, out string diskPath)
    {
        return _files.TryGetValue(path, out diskPath!);
    }

    /// <summary>All files inside the folder <paramref name="dir"/> (rooted, no trailing slash, or "/"), at any depth.</summary>
    public IEnumerable<string> FilesUnder(string dir)
    {
        if (dir == "/")
            return _paths;

        var prefix = dir + "/";
        var start = Array.BinarySearch(_paths, prefix, StringComparer.Ordinal);
        if (start < 0)
            start = ~start;

        return Range(start, prefix);
    }

    private IEnumerable<string> Range(int start, string prefix)
    {
        for (var i = start; i < _paths.Length && _paths[i].StartsWith(prefix, StringComparison.Ordinal); i++)
        {
            yield return _paths[i];
        }
    }

    private static IEnumerable<string> EnumerateDisk(string root)
    {
        if (!Directory.Exists(root))
            return [];

        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => "/" + Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'));
    }
}
