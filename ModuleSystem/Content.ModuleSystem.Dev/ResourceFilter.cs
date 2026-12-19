using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// Replaces the mounted content folders (upstream Resources and the module roots) with one
/// <see cref="VirtualContentRoot"/>, so dev runs and tests serve the same layout packaging ships.
/// </summary>
// TODO: maybe rewrite that shit with harmony IDK
internal static class ResourceFilter
{
    /// <summary>
    /// Some of the stuff like ReloadManager (hot reload) uses GetContentRoots,
    /// which returns only real roots via DirLoaders.
    /// So we put all original roots under unexisting `module-unfiltered`
    /// so hot reload still works
    /// </summary>
    private static readonly ResPath UnfilteredPrefix = new("module-unfiltered");

    public static void Apply(IResourceManager res, string repoRoot, ISawmill log)
    {
        var rootsField = FindField(res, "_contentRoots");
        var lockObj = FindField(res, "_rootMutateLock").GetValue(res)
                      ?? throw new InvalidOperationException("Content.ModuleSystem.Dev: ResourceManager._rootMutateLock is null.");

        var layout = LayoutCache.Get(repoRoot, log);
        foreach (var warning in layout.Warnings)
        {
            log.Warning(warning);
        }

        var expected = ResourceLayout.RootDirectories(repoRoot).Where(Directory.Exists).ToHashSet();

        lock (lockObj)
        {
            var roots = ((ResPath prefix, IContentRoot root)[]) rootsField.GetValue(res)!;
            var result = new List<(ResPath, IContentRoot)>();
            var replaced = new List<(ResPath, IContentRoot)>();
            var found = new HashSet<string>();
            var insertAt = -1;

            foreach (var (prefix, root) in roots)
            {
                // Only folders mounted at / hold resources; others are mount points like /Assemblies/.
                if (prefix == ResPath.Root && DirectoryOf(root) is { } dir && expected.Contains(dir))
                {
                    if (insertAt < 0)
                        insertAt = result.Count;

                    found.Add(dir);
                    replaced.Add((UnfilteredPrefix, root));
                    continue;
                }

                result.Add((prefix, root));
            }

            if (found.Count != expected.Count)
            {
                throw new InvalidOperationException(
                    $"Content.ModuleSystem.Dev: content roots not mounted at /: {string.Join(", ", expected.Except(found))}.");
            }

            result.Insert(insertAt, (ResPath.Root, new VirtualContentRoot(log)));
            rootsField.SetValue(res, result.Concat(replaced).ToArray());
        }

        log.Info($"Serving {layout.Paths.Count} content resource files from {expected.Count} roots as one layout.");
    }

    /// <summary>The disk folder of an engine DirLoader, normalized like <see cref="ResourceLayout.RootDirectories"/>.</summary>
    private static string? DirectoryOf(IContentRoot root)
    {
        if (root.GetType().Name != "DirLoader")
            return null;

        var info = (DirectoryInfo) FindField(root, "_directory").GetValue(root)!;
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(info.FullName));
    }

    private static FieldInfo FindField(object obj, string name)
    {
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) is { } field)
                return field;
        }

        throw new InvalidOperationException(
            $"Content.ModuleSystem.Dev: {obj.GetType()} has no field {name}; the engine changed, update ResourceFilter.");
    }
}
