using System.Collections.Generic;
using Content.Client.Changelog;

namespace Content.Maid.Client.Changelog;

/// <summary>
/// Joins changelog files that share a <c>Name</c> into one changelog, so the public and private Maid changelogs
/// (both <c>Maidlog</c>) show as one tab. The first file loaded keeps its <c>Order</c> and <c>AdminOnly</c>.
/// Entry ids of such files must share one sequence: the changelog workflows use the PR merge time in Unix seconds.
/// </summary>
public static class MaidChangelogMerge
{
    public static void MergeSameName(List<ChangelogManager.Changelog> changelogs)
    {
        var byName = new Dictionary<string, ChangelogManager.Changelog>();

        changelogs.RemoveAll(changelog =>
        {
            if (!byName.TryGetValue(changelog.Name, out var first))
            {
                byName[changelog.Name] = changelog;
                return false;
            }

            first.Entries.AddRange(changelog.Entries);
            return true;
        });
    }
}
