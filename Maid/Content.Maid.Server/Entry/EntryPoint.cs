using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;

namespace Content.Maid.Server.Entry;

public sealed class EntryPoint : GameServer
{
    public const string DefaultHostname = "Maid Station 14";

    public override void Init()
    {
        // Server config files and command line still override it.
        Dependencies.Resolve<IConfigurationManager>().OverrideDefault(CVars.GameHostName, DefaultHostname);
    }
}
