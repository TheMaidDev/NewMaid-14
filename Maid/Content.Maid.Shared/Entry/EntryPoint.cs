using Robust.Shared.ContentPack;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Maid.Shared.Entry;

public sealed class EntryPoint : GameShared
{
    public static readonly ResPath PartialsDirectory = new("/Prototypes/_Maid/Partials");

    public const int PartialsIndex = 0;

    public override void Init()
    {
        // Must run before prototypes are loaded; Init is early enough.
        Dependencies.Resolve<IPrototypeManager>().PartialDirectory(PartialsDirectory, PartialsIndex);
    }
}
