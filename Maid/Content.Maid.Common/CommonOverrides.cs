namespace Content.Maid.Common;

/// <summary>
/// Builds the connecting screen instead of upstream's <c>LauncherConnectingGui</c>.
/// </summary>
/// <param name="state">The <c>LauncherConnecting</c> state showing the screen.</param>
/// <returns>The <c>Control</c> to show.</returns>
public delegate object ConnectingWindowFactory(object state);

/// <summary>
/// Overrides that Maid modules assign and upstream code invokes, one delegate per hooked site.
/// IoC service on the client. Common cannot reference client types, so they are passed as <see cref="object"/>.
/// </summary>
public sealed class CommonOverrides
{
    /// <inheritdoc cref="ConnectingWindowFactory"/>
    public ConnectingWindowFactory? ConnectingWindow;
}
