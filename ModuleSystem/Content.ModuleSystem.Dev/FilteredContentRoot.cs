using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// Wraps a content root mounted at / so it serves what packaging would ship from it: excluded, moved-away and
/// replaced files look absent (can't be read, found or listed), and mapped files appear at their new paths.
/// <paramref name="exists"/> tells whether a rooted path is a file in any unfiltered root; merges need it.
/// </summary>
internal sealed class FilteredContentRoot(IContentRoot inner, ResourceRules rules, Func<string, bool> exists) : IContentRoot
{
    public IContentRoot Inner => inner;

    // The wrapped root is mounted already.
    public void Mount()
    {
    }

    public bool TryGetFile(ResPath relPath, [NotNullWhen(true)] out Stream? stream)
    {
        if (rules.Source(Rooted(relPath), exists) is not { } source)
        {
            stream = null;
            return false;
        }

        return inner.TryGetFile(Relative(source), out stream);
    }

    public bool FileExists(ResPath relPath)
    {
        return rules.Source(Rooted(relPath), exists) is { } source && inner.FileExists(Relative(source));
    }

    public IEnumerable<ResPath> FindFiles(ResPath path)
    {
        var dir = Rooted(path);
        var found = new HashSet<string>();

        // Inner files inside the searched folder, plus the sources of mappings that serve files into it.
        var candidates = inner.FindFiles(path).Select(Rooted);
        foreach (var map in rules.Mappings)
        {
            string search;
            if (Contains(dir, map.To))
                search = map.From;
            else if (ResourceRules.IsUnder(dir, map.To))
                search = map.From + dir[map.To.Length..];
            else
                continue;

            var searchPath = Relative(search);
            if (inner.FileExists(searchPath))
                candidates = candidates.Append(search);

            candidates = candidates.Concat(inner.FindFiles(searchPath).Select(Rooted));
        }

        foreach (var file in candidates)
        {
            foreach (var target in rules.Targets(file, exists))
            {
                if (Contains(dir, target) && found.Add(target))
                    yield return Relative(target);
            }
        }
    }

    public IEnumerable<string> GetRelativeFilePaths()
    {
        return inner.GetRelativeFilePaths().SelectMany(file => rules.Targets(file, exists)).Distinct();
    }

    // GetEntries is left to the interface default, which lists through FindFiles.

    private static bool Contains(string dir, string path)
    {
        return dir == "/" || ResourceRules.IsUnder(path, dir);
    }

    private static string Rooted(ResPath relPath)
    {
        return relPath.IsSelf ? "/" : relPath.ToRootedPath().ToString();
    }

    private static ResPath Relative(string rooted)
    {
        return new ResPath(rooted).ToRelativePath();
    }
}
