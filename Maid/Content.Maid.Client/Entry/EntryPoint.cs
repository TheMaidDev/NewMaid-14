using System.Collections.Generic;
using Content.Client.Changelog;
using Content.Client.Launcher;
using Content.Maid.Client.Changelog;
using Content.Maid.Client.Launcher;
using Content.Maid.Common;
using Robust.Shared.ContentPack;
using Robust.Shared.IoC;

namespace Content.Maid.Client.Entry;

public sealed class EntryPoint : GameClient
{
    public override void Init()
    {
        // Upstream builds the IoC graph in its Init and creates the first state in PostInit,
        // so overrides assigned here are in place before upstream uses them.
        var overrides = Dependencies.Resolve<CommonOverrides>();
        overrides.ConnectingWindow = state => new MaidConnectingGui((LauncherConnecting) state);
        overrides.ChangelogsLoaded = changelogs =>
            MaidChangelogMerge.MergeSameName((List<ChangelogManager.Changelog>) changelogs);
    }
}
