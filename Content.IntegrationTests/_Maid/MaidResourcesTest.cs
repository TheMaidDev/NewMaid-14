using System.Collections.Generic;
using System.Text.RegularExpressions;
using Content.ModuleSystem;
using Robust.Client.ResourceManagement;
using Robust.Shared.ContentPack;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests._Maid;

/// <summary>
/// Checks that the extra resource roots (Maid/Resources, MaidPrivate/Resources) are mounted:
/// prototypes, textures, audio and locale from each root resolve on both sides.
/// </summary>
[TestFixture]
public sealed class MaidResourcesTest
{
    private static readonly Regex WordStart = new("(?<!^)([A-Z])");

    /// Each module ships placeholders named after it: MaidPrivate has MaidPrivatePlaceholder, _MaidPrivate and maid-private-placeholder-text.
    private static IEnumerable<(string Prototype, string Folder, string Locale)> Roots()
    {
        foreach (var module in ContentModules.Enabled)
        {
            var kebab = WordStart.Replace(module.Directory, "-$1").ToLowerInvariant();
            yield return ($"{module.Directory}Placeholder", module.ResourceFolder, $"{kebab}-placeholder-text");
        }
    }

    [Test]
    public async Task ResourceRootsMounted()
    {
        await using var pair = await PoolManager.GetServerClient();

        var serverProtos = pair.Server.ResolveDependency<IPrototypeManager>();
        var serverRes = pair.Server.ResolveDependency<IResourceManager>();
        var serverLoc = pair.Server.ResolveDependency<ILocalizationManager>();
        var clientProtos = pair.Client.ResolveDependency<IPrototypeManager>();
        var clientCache = pair.Client.ResolveDependency<IResourceCache>();
        var clientLoc = pair.Client.ResolveDependency<ILocalizationManager>();

        await pair.Client.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var (proto, folder, locale) in Roots())
                {
                    Assert.That(serverProtos.HasIndex<EntityPrototype>(proto), $"Server has no {proto}");
                    Assert.That(clientProtos.HasIndex<EntityPrototype>(proto), $"Client has no {proto}");

                    var audio = new ResPath($"/Audio/{folder}/placeholder.ogg");
                    Assert.That(serverRes.ContentFileExists(audio), $"Server can't see {audio}");

                    var rsi = new ResPath($"/Textures/{folder}/placeholder.rsi");
                    Assert.That(clientCache.TryGetResource<RSIResource>(rsi, out var res) && res.RSI.TryGetState("icon", out _),
                        $"Client can't load {rsi}");

                    Assert.That(serverLoc.HasString(locale), $"Server has no locale string {locale}");
                    Assert.That(clientLoc.HasString(locale), $"Client has no locale string {locale}");
                }
            });
        });

        await pair.CleanReturnAsync();
    }
}
