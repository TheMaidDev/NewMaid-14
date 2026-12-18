#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Content.ModuleSystem;
using Content.Packaging;
using Content.ModuleSystem.Packaging;
using Robust.Packaging;
using Robust.Packaging.AssetProcessing;
using Robust.Packaging.AssetProcessing.Passes;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.IntegrationTests._Maid;

/// <summary>
/// Resource rules (resources.yaml) are applied twice: by Content.ModuleSystem.Dev in dev runs and tests, and by
/// Content.Packaging in releases. This checks that both serve the same client files, with the same sizes.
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
        });

        await pair.CleanReturnAsync();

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
    public void MoveRules()
    {
        var rules = ResourceRules.FromText(("""
            - /Textures/Excluded
            - /Textures/Old.rsi: !Move /Textures/_Maid/New.rsi
            - /Audio/a.ogg: !Move /Audio/_Maid/b.ogg
            """, "test.yaml"));

        Assert.That(rules.Exclusions, Is.EqualTo(new[] { "/Textures/Excluded" }));
        Assert.That(rules.Moves, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            // Moved files appear at the target, the source and the target's own files are gone.
            Assert.That(rules.Map("/Textures/_Maid/New.rsi/meta.json"), Is.EqualTo("/Textures/Old.rsi/meta.json"));
            Assert.That(rules.Map("Textures/_Maid/New.rsi/meta.json"), Is.EqualTo("/Textures/Old.rsi/meta.json"));
            Assert.That(rules.Map("/Textures/Old.rsi/meta.json"), Is.Null);
            Assert.That(rules.Map("/Audio/_Maid/b.ogg"), Is.EqualTo("/Audio/a.ogg"));
            Assert.That(rules.Map("/Textures/Excluded/x.png"), Is.Null);
            Assert.That(rules.Map("/Textures/Old.rsi2/x.png"), Is.EqualTo("/Textures/Old.rsi2/x.png"));

            Assert.That(rules.Source("/Textures/Old.rsi/meta.json"), Is.EqualTo("/Textures/_Maid/New.rsi/meta.json"));
            Assert.That(rules.Source("/Textures/_Maid/New.rsi/meta.json"), Is.Null);
            Assert.That(rules.Source("/Audio/a.ogg"), Is.EqualTo("/Audio/_Maid/b.ogg"));
            Assert.That(rules.Source("/Textures/Excluded/x.png"), Is.Null);
        });

        // Overlapping rule paths, also across files, and malformed entries are errors.
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: !Move /A/B", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A", "a"), ("- /A/B: !Move /C", "b")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: /B", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- /A: !Copy /B", "a")));
        Assert.Throws<InvalidDataException>(() => ResourceRules.FromText(("- !Move /A", "a")));
    }

    /// <summary>
    /// Runs the client resource inputs (upstream Resources plus module roots) through the real Maid packaging pass
    /// and returns what comes out, before the engine's own preset passes (RSI packing etc.) change anything.
    /// </summary>
    private static async Task<Dictionary<string, long>> PackagedFiles(string repoRoot, IReadOnlySet<string> ignored)
    {
        var input = new AssetPassPipe { Name = "MaidTestInput" };
        var output = new CollectPass { Name = "MaidTestOutput" };
        var rules = ModuleResources.RulesPass(repoRoot, input, output);

        output.AddDependency(input);
        AssetGraph.CalculateGraph([input, rules, output]);

        await RobustClientPackaging.WriteClientResources(repoRoot, input, SharedPackaging.AdditionalIgnoredResources);
        await ModuleResources.WriteExtraResources(repoRoot, input, ignored, default);
        input.InjectFinished();
        await output.FinishedTask;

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
