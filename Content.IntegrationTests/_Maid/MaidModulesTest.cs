using System.Linq;
using Robust.Shared.ContentPack;

namespace Content.IntegrationTests._Maid;

[TestFixture]
public sealed class MaidModulesTest
{
    [Test]
    public async Task ModulesLoaded()
    {
        await using var pair = await PoolManager.GetServerClient();

        var server = pair.Server.ResolveDependency<IModLoader>().LoadedModules.ToHashSet();
        var client = pair.Client.ResolveDependency<IModLoader>().LoadedModules.ToHashSet();

        Assert.Multiple(() =>
        {
            foreach (var assembly in MaidTestAssemblies.Shared.Concat(MaidTestAssemblies.Server))
            {
                Assert.That(server, Does.Contain(assembly), $"Server did not load {assembly.GetName().Name}");
            }

            foreach (var assembly in MaidTestAssemblies.Shared.Concat(MaidTestAssemblies.Client))
            {
                Assert.That(client, Does.Contain(assembly), $"Client did not load {assembly.GetName().Name}");
            }
        });

        await pair.CleanReturnAsync();
    }
}
