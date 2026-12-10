using System.Globalization;
using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// A link that matched a route: its path, the values of the route's parameters and the query values.
/// </summary>
/// <remarks>
/// A link can carry a secret (a gift code, a pairing token). Spine never writes a link, its path or its
/// values to the console or a log, and a handler should not either.
/// </remarks>
public sealed class SpineLink
{
    private readonly IReadOnlyDictionary<string, string> _values;

    internal SpineLink(string path, Uri? uri, SpineLinkSource source, IReadOnlyDictionary<string, string> parameters, IReadOnlyDictionary<string, string> query)
    {
        Path = path;
        Uri = uri;
        Source = source;
        Parameters = parameters;
        Query = query;

        var values = new Dictionary<string, string>(query, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in parameters)
            values[name] = value;
        _values = values;
    }

    /// <summary>The path the route matched, starting with a slash: <c>/game/42</c>.</summary>
    public string Path { get; }

    /// <summary>The whole link when it came as a URL; <see langword="null"/> for a route given as a path.</summary>
    public Uri? Uri { get; }

    /// <summary>Where the link came from.</summary>
    public SpineLinkSource Source { get; }

    /// <summary>The values of the route's parameters, by name: <c>id</c> of <c>/game/{id}</c>.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    /// <summary>The query values, by name. A name given twice keeps its last value.</summary>
    public IReadOnlyDictionary<string, string> Query { get; }

    /// <summary>
    /// A parameter or, when the route has none of that name, a query value, converted to
    /// <typeparamref name="T"/>: a string, a whole or decimal number, a <see cref="bool"/>, a
    /// <see cref="Guid"/>, a <see cref="DateOnly"/> or <see cref="DateTimeOffset"/> in ISO 8601, or an enum by name.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The link has no value of that name.</exception>
    /// <exception cref="FormatException">The value is not a <typeparamref name="T"/>.</exception>
    public T Get<T>(string name)
    {
        if (!_values.TryGetValue(name, out var text))
            throw new KeyNotFoundException($"The link has no value named '{name}'.");

        return LinkValue.TryConvert(text, typeof(T), out var value)
            ? (T)value!
            : throw new FormatException($"The link's '{name}' is not a {typeof(T).Name}.");
    }

    /// <summary>
    /// As <see cref="Get{T}"/>, for a value that may be missing: an optional query value. A value that is
    /// missing or not a <typeparamref name="T"/> gives <paramref name="fallback"/>.
    /// </summary>
    public T? GetOrDefault<T>(string name, T? fallback = default) =>
        _values.TryGetValue(name, out var text) && LinkValue.TryConvert(text, typeof(T), out var value) ? (T)value! : fallback;
}

/// <summary>The conversions a link's values have, all culture-invariant.</summary>
internal static class LinkValue
{
    public static bool TryConvert(string text, Type type, out object? value)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        value = null;

        if (type == typeof(string)) { value = text; return true; }
        if (type == typeof(int)) { var ok = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v); value = v; return ok; }
        if (type == typeof(long)) { var ok = long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v); value = v; return ok; }
        if (type == typeof(double)) { var ok = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v); value = v; return ok; }
        if (type == typeof(decimal)) { var ok = decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var v); value = v; return ok; }
        if (type == typeof(bool)) { var ok = bool.TryParse(text, out var v); value = v; return ok; }
        if (type == typeof(Guid)) { var ok = Guid.TryParse(text, out var v); value = v; return ok; }
        if (type == typeof(DateOnly)) { var ok = DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var v); value = v; return ok; }
        if (type == typeof(DateTimeOffset)) { var ok = DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var v); value = v; return ok; }
        if (type.IsEnum) { var ok = Enum.TryParse(type, text, ignoreCase: true, out var v) && Enum.IsDefined(type, v!); value = v; return ok; }

        return false;
    }

    /// <summary>Whether a link's value converts to <paramref name="type"/>.</summary>
    public static bool IsSupported(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsEnum || type == typeof(string) || type == typeof(int) || type == typeof(long) || type == typeof(double) || type == typeof(decimal)
            || type == typeof(bool) || type == typeof(Guid) || type == typeof(DateOnly) || type == typeof(DateTimeOffset);
    }

    /// <summary>The type a constraint in a pattern names (<c>{id:int}</c>), or <see langword="null"/> for one Spine does not have.</summary>
    public static Type? ConstraintType(string constraint) => constraint.ToLowerInvariant() switch
    {
        "int" => typeof(int),
        "long" => typeof(long),
        "double" => typeof(double),
        "decimal" => typeof(decimal),
        "bool" => typeof(bool),
        "guid" => typeof(Guid),
        "date" => typeof(DateOnly),
        "string" => typeof(string),
        _ => null,
    };
}
