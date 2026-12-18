using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// Wraps a content root mounted at / so it serves what packaging would ship from it: excluded, moved-away and
/// replaced files look absent (can't be read, found or listed), and moved files appear at their new path.
/// </summary>
internal sealed class FilteredContentRoot(IContentRoot inner, ResourceRules rules) : IContentRoot
{
    public IContentRoot Inner => inner;

    // The wrapped root is mounted already.
    public void Mount()
    {
    }

    public bool TryGetFile(ResPath relPath, [NotNullWhen(true)] out Stream? stream)
    {
        if (rules.Source(Rooted(relPath)) is not { } source)
        {
            stream = null;
            return false;
        }

        return inner.TryGetFile(Relative(source), out stream);
    }

    public bool FileExists(ResPath relPath)
    {
        return rules.Source(Rooted(relPath)) is { } source && inner.FileExists(Relative(source));
    }

    public IEnumerable<ResPath> FindFiles(ResPath path)
    {
        var dir = Rooted(path);

        // Files that stay where they are.
        foreach (var file in inner.FindFiles(path))
        {
            var rooted = Rooted(file);
            if (rules.Map(rooted) == rooted)
                yield return file;
        }

        // Files moved into the searched folder from anywhere.
        foreach (var move in rules.Moves)
        {
            string search;
            if (Contains(dir, move.To))
                search = move.From;
            else if (ResourceRules.IsUnder(dir, move.To))
                search = move.From + dir[move.To.Length..];
            else
                continue;

            var searchPath = Relative(search);
            if (inner.FileExists(searchPath))
                yield return Relative(rules.Map(search)!);

            foreach (var file in inner.FindFiles(searchPath))
            {
                yield return Relative(rules.Map(Rooted(file))!);
            }
        }
    }

    public IEnumerable<string> GetRelativeFilePaths()
    {
        foreach (var file in inner.GetRelativeFilePaths())
        {
            if (rules.Map(file) is { } mapped)
                yield return mapped;
        }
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
