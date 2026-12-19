using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Content.ModuleSystem;
using Robust.Shared.ContentPack;
using Robust.Shared.Log;
using Robust.Shared.Utility;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// One content root mounted at / in place of the content folders: serves the files of the current
/// <see cref="ResourceLayout"/> (<see cref="LayoutCache"/>), read from disk on every access.
/// </summary>
internal sealed class VirtualContentRoot(ISawmill log) : IContentRoot
{
    private ResourceLayout Layout => LayoutCache.Current(log);

    // Nothing to mount: the layout is loaded already.
    public void Mount()
    {
    }

    public bool TryGetFile(ResPath relPath, [NotNullWhen(true)] out Stream? stream)
    {
        stream = null;
        if (!Layout.TryGetDiskPath(Rooted(relPath), out var disk))
            return false;

        try
        {
            stream = File.OpenRead(disk);
            return true;
        }
        // Deleted since the layout was built; the watcher rebuilds it.
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
    }

    public bool FileExists(ResPath relPath)
    {
        return Layout.Contains(Rooted(relPath));
    }

    public IEnumerable<ResPath> FindFiles(ResPath path)
    {
        return Layout.FilesUnder(Rooted(path)).Select(file => new ResPath(file[1..]));
    }

    public IEnumerable<string> GetRelativeFilePaths()
    {
        return Layout.Paths;
    }

    // GetEntries is left to the interface default, which lists through FindFiles.

    // Clean: content references paths like /Audio//Weapons/x.ogg, which the engine's DirLoader serves because the
    // OS ignores the empty segment; the layout holds clean paths only.
    private static string Rooted(ResPath relPath)
    {
        var path = relPath.Clean().CanonPath.TrimEnd('/');
        return path is "" or "." ? "/" : "/" + path;
    }
}
