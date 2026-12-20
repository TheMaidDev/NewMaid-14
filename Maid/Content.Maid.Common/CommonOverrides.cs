namespace Content.Maid.Common;

/// <summary>
/// Builds the connecting screen instead of upstream's <c>LauncherConnectingGui</c>.
/// </summary>
/// <param name="state">The <c>LauncherConnecting</c> state showing the screen.</param>
/// <returns>The <c>Control</c> to show.</returns>
public delegate object ConnectingWindowFactory(object state);

/// <summary>
/// Changes the changelogs read from <c>/Changelog/</c> in place, before they are sorted by <c>Order</c>.
/// Runs for every load (startup notification and each opening of the changelog window), on a background thread.
/// </summary>
/// <param name="changelogs">The <c>List&lt;ChangelogManager.Changelog&gt;</c> that was loaded.</param>
public delegate void ChangelogsLoadedHandler(object changelogs);

/// <summary>
/// Overrides that Maid modules assign and upstream code invokes, one delegate per hooked site.
/// IoC service on the client. Common cannot reference client types, so they are passed as <see cref="object"/>.
/// </summary>
public sealed class CommonOverrides
{
    /// <inheritdoc cref="ConnectingWindowFactory"/>
    public ConnectingWindowFactory? ConnectingWindow;

    /// <inheritdoc cref="ChangelogsLoadedHandler"/>
    public ChangelogsLoadedHandler? ChangelogsLoaded;
}
