using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// Wraps a mounted content root so that excluded files look absent: they can't be read, found or listed.
/// </summary>
internal sealed class FilteredContentRoot(ResPath prefix, IContentRoot inner, ResourceRules rules) : IContentRoot
{
    public IContentRoot Inner => inner;

    // The wrapped root is mounted already.
    public void Mount()
    {
    }

    public bool TryGetFile(ResPath relPath, [NotNullWhen(true)] out Stream? stream)
    {
        if (Hidden(relPath))
        {
            stream = null;
            return false;
        }

        return inner.TryGetFile(relPath, out stream);
    }

    public bool FileExists(ResPath relPath)
    {
        return !Hidden(relPath) && inner.FileExists(relPath);
    }

    public IEnumerable<ResPath> FindFiles(ResPath path)
    {
        return inner.FindFiles(path).Where(file => !Hidden(file));
    }

    public IEnumerable<string> GetRelativeFilePaths()
    {
        return inner.GetRelativeFilePaths().Where(file => !Hidden(new ResPath(file).ToRelativePath()));
    }

    // GetEntries is left to the interface default, which lists through the filtered FindFiles.

    private bool Hidden(ResPath relPath)
    {
        return rules.IsExcluded((prefix / relPath).ToString());
    }
}
