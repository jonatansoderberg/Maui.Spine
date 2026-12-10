using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Core;

/// <summary>What a link is once its scheme and host are set aside: a path and the query values.</summary>
internal readonly record struct ParsedLink(string[] Segments, IReadOnlyDictionary<string, string> Query, Uri? Uri)
{
    public string Path => "/" + string.Join('/', Segments);

    /// <summary>
    /// Reads a URL or a path. An app link (<c>https://example.com/game/42</c>) gives its path. A custom-scheme
    /// link has no host of its own, so what stands in the host's place is the first segment:
    /// <c>myapp://game/42</c> and <c>myapp:/game/42</c> are both <c>/game/42</c>. A path is taken as it is,
    /// with or without the first slash.
    /// </summary>
    public static ParsedLink? Parse(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return null;

        link = link.Trim();
        string path, query;
        Uri? uri = null;

        // On Unix "/game/42" parses as an absolute file URI; a path is never a URL here.
        if (!link.StartsWith('/') && link.Contains(':') && Uri.TryCreate(link, UriKind.Absolute, out var parsed) && !parsed.IsFile)
        {
            uri = parsed;
            var web = parsed.Scheme is "http" or "https";
            path = web || parsed.Host.Length == 0 ? parsed.AbsolutePath : "/" + parsed.Host + parsed.AbsolutePath;
            query = parsed.Query;
        }
        else
        {
            var mark = link.IndexOf('?');
            path = mark < 0 ? link : link[..mark];
            query = mark < 0 ? "" : link[mark..];

            var fragment = path.IndexOf('#');
            if (fragment >= 0)
                path = path[..fragment];
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToArray();
        return new ParsedLink(segments, ParseQuery(query), uri);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var fragment = query.IndexOf('#');
        if (fragment >= 0)
            query = query[..fragment];

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = pair.IndexOf('=');
            var name = Uri.UnescapeDataString((equals < 0 ? pair : pair[..equals]).Replace('+', ' '));
            if (name.Length > 0)
                values[name] = equals < 0 ? "" : Uri.UnescapeDataString(pair[(equals + 1)..].Replace('+', ' '));
        }

        return values;
    }
}

/// <summary>
/// A route's pattern: literal segments and parameters in braces, each with an optional type
/// (<c>/game/{id:int}</c>, <c>/invite/{code}</c>). Literals match without regard to case; a typed
/// parameter matches only a value of its type, so <c>/game/{id:int}</c> and <c>/game/{name}</c> can both be mapped.
/// </summary>
internal sealed class LinkPattern
{
    private readonly (string Text, bool IsParameter, Type? Type)[] _segments;

    public LinkPattern(string pattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        Text = pattern;

        _segments = [.. pattern.Split('?')[0].Split('/', StringSplitOptions.RemoveEmptyEntries).Select(static segment =>
        {
            if (!segment.StartsWith('{') || !segment.EndsWith('}'))
                return segment.Contains('{') || segment.Contains('}')
                    ? throw new ArgumentException($"A parameter fills its whole segment: '{segment}'.")
                    : (segment, false, (Type?)null);

            var parts = segment[1..^1].Split(':', 2);
            if (parts[0].Length == 0)
                throw new ArgumentException("A parameter needs a name: {id}.");

            return parts.Length == 1
                ? (parts[0], true, null)
                : (parts[0], true, LinkValue.ConstraintType(parts[1]) ?? throw new ArgumentException($"'{parts[1]}' is not a parameter type. The types are int, long, double, decimal, bool, guid, date and string."));
        })];

        if (ParameterNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() != ParameterNames.Count())
            throw new ArgumentException($"The pattern '{pattern}' names a parameter twice.");
    }

    /// <summary>The pattern as it was written. Patterns are the app's own text, not a link's, and may be logged.</summary>
    public string Text { get; }

    public IEnumerable<string> ParameterNames => _segments.Where(static s => s.IsParameter).Select(static s => s.Text);

    public IReadOnlyDictionary<string, string>? Match(string[] segments)
    {
        if (segments.Length != _segments.Length)
            return null;

        var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < segments.Length; i++)
        {
            var (text, isParameter, type) = _segments[i];

            if (!isParameter)
            {
                if (!string.Equals(text, segments[i], StringComparison.OrdinalIgnoreCase))
                    return null;
            }
            else if (type is not null && !LinkValue.TryConvert(segments[i], type, out _))
            {
                return null;
            }
            else
            {
                parameters[text] = segments[i];
            }
        }

        return parameters;
    }
}

/// <summary>
/// Takes every link the app is given, in the order they came, once the app can show something: a link that
/// arrives at a cold start waits for <c>ready</c>. A link goes to the first interceptor that takes it (a
/// package's own links), else to the first route whose pattern matches, in the order they were mapped.
/// </summary>
internal sealed class LinkRouter(
    IReadOnlyList<(LinkPattern Pattern, Func<SpineLink, IServiceProvider, Task> Handler)> routes,
    Task ready,
    IServiceProvider services,
    Func<IEnumerable<Func<Uri, bool>>>? interceptors = null,
    Func<Func<Task<bool>>, Task<bool>>? invoke = null,
    Action<string>? log = null)
{
    private readonly object _gate = new();
    private Task _tail = ready;
    private bool _saidUnknown;

    /// <summary>Routes <paramref name="link"/> after every link given before it; the result says whether something took it.</summary>
    public Task<bool> RouteAsync(string? link, SpineLinkSource source)
    {
        lock (_gate)
        {
            var task = RunAfter(_tail, link, source);
            _tail = task;
            return task;
        }
    }

    private async Task<bool> RunAfter(Task previous, string? link, SpineLinkSource source)
    {
        try { await previous.ConfigureAwait(false); }
        catch { /* An earlier link's failure is its own. */ }

        try
        {
            return await (invoke is null ? Dispatch(link, source) : invoke(() => Dispatch(link, source))).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            // The exception's message may quote the link; its type cannot.
            log?.Invoke($"[Spine] A link's route failed with {e.GetType().Name}. Links are not logged.");
            return false;
        }
    }

    private async Task<bool> Dispatch(string? link, SpineLinkSource source)
    {
        if (ParsedLink.Parse(link) is not { } parsed)
            return false;

        if (parsed.Uri is { } uri && interceptors is not null)
        {
            foreach (var intercept in interceptors())
            {
                if (intercept(uri))
                    return true;
            }
        }

        // A notification's route in an app that maps no routes is the app's own to read, as before.
        if (routes.Count == 0 && source == SpineLinkSource.Notification)
            return false;

        foreach (var (pattern, handler) in routes)
        {
            if (pattern.Match(parsed.Segments) is { } parameters)
            {
                await handler(new SpineLink(parsed.Path, parsed.Uri, source, parameters, parsed.Query), services);
                return true;
            }
        }

        if (!_saidUnknown)
        {
            _saidUnknown = true;
            log?.Invoke("[Spine] A link to the app matched no route in options.Links, and Spine did nothing with it. Links are not logged; this is said once.");
        }

        return false;
    }
}
