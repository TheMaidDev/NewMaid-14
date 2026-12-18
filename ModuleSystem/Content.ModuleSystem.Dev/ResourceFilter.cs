using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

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

    public static void Apply(IResourceManager res, ResourceRules rules, ISawmill log)
    {
        var rootsField = FindField(res, "_contentRoots");
        var lockObj = FindField(res, "_rootMutateLock").GetValue(res)
                      ?? throw new InvalidOperationException("Content.ModuleSystem.Dev: ResourceManager._rootMutateLock is null.");

        if (rules.IsEmpty)
            return;

        lock (lockObj)
        {
            var roots = ((ResPath prefix, IContentRoot root)[]) rootsField.GetValue(res)!;
            var filtered = new List<(ResPath, IContentRoot)>();
            var originals = new List<(ResPath, IContentRoot)>();

            bool Exists(string rooted)
            {
                var path = new ResPath(rooted).ToRelativePath();
                return originals.Any(o => o.Item2.FileExists(path));
            }

            foreach (var (prefix, root) in roots)
            {
                // Only roots mounted at / hold resources; others are mount points like /Assemblies/.
                if (prefix != ResPath.Root || root is FilteredContentRoot)
                {
                    filtered.Add((prefix, root));
                    continue;
                }

                filtered.Add((prefix, new FilteredContentRoot(root, rules, Exists)));
                originals.Add((UnfilteredPrefix, root));
            }

            rootsField.SetValue(res, filtered.Concat(originals).ToArray());

            foreach (var excluded in rules.Exclusions)
            {
                if (!MatchesAny(originals, excluded))
                    log.Warning($"Exclusion {excluded} matches no resource.");
            }

            foreach (var map in rules.Mappings)
            {
                if (!MatchesAny(originals, map.From))
                    log.Warning($"Mapping {map.To}: {map.From} ({map.Kind}) matches no resource.");
            }

            log.Info($"Applying {rules.Exclusions.Count} exclusions and {rules.Mappings.Count} mappings in {originals.Count} roots.");
        }
    }

    private static bool MatchesAny(List<(ResPath, IContentRoot)> roots, string rooted)
    {
        var path = new ResPath(rooted).ToRelativePath();
        return roots.Any(o => o.Item2.FileExists(path) || o.Item2.FindFiles(path).Any());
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
