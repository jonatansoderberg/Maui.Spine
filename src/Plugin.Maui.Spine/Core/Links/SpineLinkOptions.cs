using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The app's routes: which code a link runs. One table for the links that open the app (custom scheme and
/// app links), a notification's route and a widget's link.
/// </summary>
/// <example>
/// <code>
/// builder.UseSpine(options =>
/// {
///     options.Links.OpenWith&lt;GamePage, int&gt;("/game/{id:int}");
///     options.Links.Map("/invite/{code}", (link, services) =>
///         services.GetRequiredService&lt;IInvites&gt;().AcceptAsync(link.Get&lt;string&gt;("code")));
/// });
/// </code>
/// </example>
public sealed partial class SpineLinkOptions
{
    internal List<(LinkPattern Pattern, Func<SpineLink, IServiceProvider, Task> Handler)> Routes { get; } = [];

    /// <summary>
    /// Runs <paramref name="handler"/> for a link whose path matches <paramref name="pattern"/>:
    /// literal segments and parameters in braces, each with an optional type
    /// (<c>/game/{id:int}</c>; int, long, double, decimal, bool, guid, date, string). Routes are tried in
    /// the order they were mapped. The handler runs on the main thread once the app's first page is in
    /// place, also for a link that started the app.
    /// </summary>
    public SpineLinkOptions Map(string pattern, Func<SpineLink, IServiceProvider, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Routes.Add((new LinkPattern(pattern), handler));
        return this;
    }

    /// <inheritdoc cref="Map(string, Func{SpineLink, IServiceProvider, Task})"/>
    public SpineLinkOptions Map(string pattern, Func<SpineLink, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return Map(pattern, (link, _) => handler(link));
    }

    /// <inheritdoc cref="Map(string, Func{SpineLink, IServiceProvider, Task})"/>
    public SpineLinkOptions Map(string pattern, Action<SpineLink> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return Map(pattern, (link, _) =>
        {
            handler(link);
            return Task.CompletedTask;
        });
    }
}
