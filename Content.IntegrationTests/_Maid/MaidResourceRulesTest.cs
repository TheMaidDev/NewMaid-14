#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Content.ModuleSystem;
using Content.Packaging;
using Content.ModuleSystem.Packaging;
using Robust.Packaging;
using Robust.Packaging.AssetProcessing;

using Robust.Shared.ContentPack;
using Robust.Shared.Utility;
using System;

namespace Content.IntegrationTests._Maid;

/// <summary>
/// Dev runs and tests (Content.ModuleSystem.Dev) and packaging both serve <see cref="ResourceLayout"/>.
/// This checks the wiring: both serve the same client files, with the same sizes. And the layout rules themselves.
/// </summary>
[TestFixture]
public sealed class MaidResourceRulesTest
{
    private const int MaxReported = 50;

    [Test]
    public async Task DevMatchesPackaging()
    {
        var repoRoot = ModuleDetection.FindRepoRoot(TestContext.CurrentContext.TestDirectory);

        // Same ignore set as ClientPackaging; it applies to the top-level entries of each resource root.
        var ignored = RobustClientPackaging.ClientIgnoredResources
            .Union(RobustSharedPackaging.SharedIgnoredResources)
            .Union(SharedPackaging.AdditionalIgnoredResources)
            .ToHashSet();

        var packaged = await PackagedFiles(repoRoot, ignored);

        // Engine resources are mounted in dev, but packaged separately with the engine.
        var engineRoot = Path.Combine(repoRoot, "RobustToolbox", "Resources");
        var engineFiles = Directory.EnumerateFiles(engineRoot, "*", SearchOption.AllDirectories)
            .Select(file => "/" + Path.GetRelativePath(engineRoot, file).Replace(Path.DirectorySeparatorChar, '/'))
            .ToHashSet();

        var dev = await DevFiles(engineFiles, ignored);

        var problems = new List<string>();
        foreach (var path in dev.Keys.Union(packaged.Keys).Order())
        {
            var inDev = dev.TryGetValue(path, out var devSize);
            var inPackage = packaged.TryGetValue(path, out var packageSize);

            if (!inPackage)
                problems.Add($"only in dev: {path}");
            else if (!inDev)
                problems.Add($"only in package: {path}");
            else if (devSize != packageSize)
                problems.Add($"size differs: {path} (dev {devSize}, package {packageSize})");
        }

        Assert.That(problems, Is.Empty,
            $"Dev and packaged client resources differ ({problems.Count}):\n" +
            string.Join("\n", problems.Take(MaxReported)));
    }

    [Test]
    public void MappingRules()
    {
        var rules = ResourceRules.FromText(("""
            - /Excluded
            - /Copy: /_Maid/Copy
            - /Move.rsi: !Move /_Maid/Move.rsi
            - /Merge: !Merge /_Maid/Merge
            - /File.ogg: !Move /_Maid/File.ogg
            - /Missing: !Move /_Maid/Missing
            """, "test.yaml"));

        // Upstream root first, as mounted; merge sources win over earlier roots too.
        var layout = ResourceLayout.Build(
        [
            ("U", ["/Excluded/a", "/Copy/old", "/Move.rsi/old.png", "/Merge/old", "/Merge/both", "/File.ogg", "/Other"]),
            ("M", ["/_Maid/Copy/new", "/_Maid/Move.rsi/new.png", "/_Maid/Merge/new", "/_Maid/Merge/both", "/_Maid/File.ogg"]),
        ], rules);

        var expected = new Dictionary<string, string>
        {
            ["/Copy/new"] = "M/_Maid/Copy/new",
            ["/_Maid/Copy/new"] = "M/_Maid/Copy/new",
            ["/Move.rsi/new.png"] = "M/_Maid/Move.rsi/new.png",
            ["/Merge/old"] = "U/Merge/old",
            ["/Merge/both"] = "M/_Maid/Merge/both",
            ["/Merge/new"] = "M/_Maid/Merge/new",
            ["/File.ogg"] = "M/_Maid/File.ogg",
            ["/Other"] = "U/Other",
        };

        var served = layout.Paths.ToDictionary(path => path, path =>
        {
            layout.TryGetDiskPath(path, out var disk);
            return disk.Replace(Path.DirectorySeparatorChar, '/');
        });

        Assert.That(served, Is.EquivalentTo(expected));
        Assert.That(layout.FilesUnder("/Merge"), Is.EqualTo(new[] { "/Merge/both", "/Merge/new", "/Merge/old" }));
        Assert.That(layout.FilesUnder("/Merg"), Is.Empty);
        Assert.That(layout.Warnings, Has.Count.EqualTo(1).And.Some.Contains("/_Maid/Missing"));

        // The same path in two roots is an error, also differing only in case.
        Assert.Throws<InvalidOperationException>(() => ResourceLayout.Build([("U", ["/A/b"]), ("M", ["/a/B"])], rules));

        // Overlapping rule paths, also across files, and malformed entries are errors.
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: !Move /A/B", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A", "a"), ("- /A/B: /C", "b")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: !Copy /B", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- !Move /A", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: B", "a")));
    }

    /// <summary>Client VFS files outside the engine and ignored folders, with their sizes.</summary>
    // Own method so the pair is disposed right after its clean return: a later dispose would dirty-dispose it
    // while another test has already borrowed it from the pool.
    private static async Task<Dictionary<string, long>> DevFiles(HashSet<string> engineFiles, HashSet<string> ignored)
    {
        await using var pair = await PoolManager.GetServerClient();
        var res = pair.Client.ResolveDependency<IResourceManager>();
        var dev = new Dictionary<string, long>();

        await pair.Client.WaitPost(() =>
        {
            foreach (var path in res.ContentFindFiles(ResPath.Root))
            {
                var str = path.ToString();
                if (engineFiles.Contains(str) || ignored.Contains(str.Split('/')[1]))
                    continue;

                using var stream = res.ContentFileRead(path);
                dev[str] = stream.Length;
            }

            // Content references paths with an empty segment (/Audio//Weapons/...); the engine's own roots serve them.
            var nested = dev.Keys.First(p => p.Count(c => c == '/') > 1);
            var unclean = new ResPath(nested.Insert(nested.IndexOf('/', 1), "/"));
            Assert.That(res.ContentFileExists(unclean), $"{unclean} is not served");
            using (res.ContentFileRead(unclean)) { }
        });

        await pair.CleanReturnAsync();
        return dev;
    }

    /// <summary>
    /// Runs the client resource layout through the real Maid packaging call and returns what it writes,
    /// before the engine's asset passes (RSI packing etc.) change anything.
    /// </summary>
    private static async Task<Dictionary<string, long>> PackagedFiles(string repoRoot, IReadOnlySet<string> ignored)
    {
        var output = new CollectPass { Name = "MaidTestOutput" };
        await ModuleResources.WriteResources(repoRoot, output, ignored, new PackageLoggerConsole(), default);
        return output.Files;
    }

    private sealed class CollectPass : AssetPass
    {
        public readonly Dictionary<string, long> Files = new();

        protected override AssetFileAcceptResult AcceptFile(AssetFile file)
        {
            long size;
            if (file is AssetFileDisk disk)
                size = new FileInfo(disk.DiskPath).Length;
            else
            {
                using var stream = file.Open();
                size = stream.Length;
            }

            lock (Files)
            {
                Files["/" + file.Path.TrimStart('/')] = size;
            }

            return AssetFileAcceptResult.Consumed;
        }
    }
}
