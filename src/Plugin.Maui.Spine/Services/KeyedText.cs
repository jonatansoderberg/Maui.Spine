using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Services;

/// <summary>
/// A text written in an attribute, which cannot read the string store: the text itself, or its key there
/// (<c>"Settings.Title"</c>). Remembers the key and what it gave, so a culture change gives the new text unless the
/// page has put its own there since.
/// </summary>
internal struct KeyedText
{
    private string? _key;
    private string? _shown;

    /// <summary>The store's text for <paramref name="text"/> when it is one of its keys, otherwise <paramref name="text"/> as written.</summary>
    public static string Lookup(string text) =>
        text.Length > 0 && SpineStrings.Current.Has(text) ? SpineStrings.Current[text] : text;

    /// <inheritdoc cref="Lookup"/>
    public string? Resolve(string? text)
    {
        _key = !string.IsNullOrEmpty(text) && SpineStrings.Current.Has(text) ? text : null;
        return _shown = _key is null ? text : SpineStrings.Current[_key];
    }

    /// <summary>
    /// After a culture change: the key's new text, when <paramref name="current"/> is still the text the key gave.
    /// </summary>
    public bool TryRefresh(string? current, out string text)
    {
        text = string.Empty;

        if (_key is null || current != _shown)
            return false;

        text = _shown = SpineStrings.Current[_key];
        return text != current;
    }
}
