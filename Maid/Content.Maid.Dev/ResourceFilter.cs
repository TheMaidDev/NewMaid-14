using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Utility;

namespace Content.Maid.Dev;

// TODO: maybe rewrite that shit with harmony IDK
internal static class ResourceFilter
{
    /// <summary>
    /// Some of the stuff like ReloadManager (hot reload) uses GetContentRoots,
    /// which returns only real roots via DirLoaders.
    /// So we put all original roots under unexisting `maid-unfiltered`
    /// so hot reload still works
    /// </summary>
    private static readonly ResPath UnfilteredPrefix = new("maid-unfiltered");

    public static void Apply(IResourceManager res, MaidExclusions exclusions, ISawmill log)
    {
        var rootsField = FindField(res, "_contentRoots");
        var lockObj = FindField(res, "_rootMutateLock").GetValue(res)
                      ?? throw new InvalidOperationException("Content.Maid.Dev: ResourceManager._rootMutateLock is null.");

        if (exclusions.IsEmpty)
            return;

        lock (lockObj)
        {
            var roots = ((ResPath prefix, IContentRoot root)[]) rootsField.GetValue(res)!;
            var filtered = new List<(ResPath, IContentRoot)>();
            var originals = new List<(ResPath, IContentRoot)>();

            foreach (var (prefix, root) in roots)
            {
                // Only roots mounted at / hold resources; others are mount points like /Assemblies/.
                if (prefix != ResPath.Root || root is FilteredContentRoot)
                {
                    filtered.Add((prefix, root));
                    continue;
                }

                filtered.Add((prefix, new FilteredContentRoot(prefix, root, exclusions)));
                originals.Add((UnfilteredPrefix, root));
            }

            rootsField.SetValue(res, filtered.Concat(originals).ToArray());

            foreach (var excluded in exclusions.Prefixes)
            {
                var path = new ResPath(excluded).ToRelativePath();
                if (!originals.Any(o => o.Item2.FileExists(path) || o.Item2.FindFiles(path).Any()))
                    log.Warning($"Exclusion {excluded} matches no resource.");
            }

            log.Info($"Hiding {exclusions.Prefixes.Count} excluded resource paths in {originals.Count} roots.");
        }
    }

    private static FieldInfo FindField(object obj, string name)
    {
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) is { } field)
                return field;
        }

        throw new InvalidOperationException(
            $"Content.Maid.Dev: {obj.GetType()} has no field {name}; the engine changed, update ResourceFilter.");
    }
}
