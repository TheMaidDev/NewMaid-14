using System;
using System.Collections.Generic;
using System.IO;
using Content.ModuleSystem;
using Robust.Shared.Log;

namespace Content.ModuleSystem.Dev;

/// <summary>
/// One <see cref="ResourceLayout"/> per process, shared by every game instance in it (the integration test pool
/// runs many). It is rebuilt on the next access after a file or folder is added, removed or renamed in a content
/// root, or a module's rules file changes; edits to existing files need no rebuild, reads go to disk.
/// </summary>
internal static class LayoutCache
{
    private static readonly object Lock = new();
    private static readonly List<FileSystemWatcher> Watchers = new();
    private static string? _repoRoot;
    private static ResourceLayout? _layout;
    private static volatile bool _dirty;

    /// <summary>The layout of <paramref name="repoRoot"/>, loaded and watched on first use. Load errors are thrown.</summary>
    public static ResourceLayout Get(string repoRoot, ISawmill log)
    {
        lock (Lock)
        {
            if (_layout == null)
            {
                _layout = ResourceLayout.Load(repoRoot);
                _repoRoot = repoRoot;
                Watch(repoRoot);
            }
            else if (_repoRoot != repoRoot)
            {
                throw new InvalidOperationException($"Content.ModuleSystem.Dev: layout already loaded for {_repoRoot}, not {repoRoot}.");
            }
        }

        return Current(log);
    }

    /// <summary>The current layout, rebuilt first if something changed. A failed rebuild is logged and keeps the old one.</summary>
    public static ResourceLayout Current(ISawmill log)
    {
        if (!_dirty)
            return _layout!;

        lock (Lock)
        {
            if (!_dirty)
                return _layout!;

            // Cleared first, so changes during the rebuild trigger another one.
            _dirty = false;
            try
            {
                _layout = ResourceLayout.Load(_repoRoot!);
                foreach (var warning in _layout.Warnings)
                {
                    log.Warning(warning);
                }

                log.Debug($"Rebuilt the resource layout: {_layout.Paths.Count} files.");
            }
            catch (Exception e)
            {
                log.Error($"Resource layout not rebuilt, still serving the previous one: {e.Message}");
            }

            return _layout!;
        }
    }

    private static void Watch(string repoRoot)
    {
        foreach (var root in ResourceLayout.RootDirectories(repoRoot))
        {
            if (!Directory.Exists(root))
                continue;

            Add(new FileSystemWatcher(root)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
            });
        }

        foreach (var module in ContentModules.Enabled)
        {
            var rules = Path.Combine(repoRoot, module.RulesFile);
            if (Path.GetDirectoryName(rules) is not { } dir || !Directory.Exists(dir))
                continue;

            Add(new FileSystemWatcher(dir, Path.GetFileName(rules))
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            });
        }
    }

    private static void Add(FileSystemWatcher watcher)
    {
        watcher.Created += (_, _) => _dirty = true;
        watcher.Deleted += (_, _) => _dirty = true;
        watcher.Renamed += (_, _) => _dirty = true;
        watcher.Changed += (_, _) => _dirty = true;
        // Buffer overflow: events were lost.
        watcher.Error += (_, _) => _dirty = true;
        watcher.EnableRaisingEvents = true;
        Watchers.Add(watcher);
    }
}
