using System.Collections.Generic;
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
    private static IEnumerable<(string Prototype, string Folder, string Locale)> Roots()
    {
        yield return ("MaidPlaceholder", "_Maid", "maid-placeholder-text");
#if MAID_PRIVATE
        yield return ("MaidPrivatePlaceholder", "_MaidPrivate", "maid-private-placeholder-text");
#endif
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
