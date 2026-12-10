namespace Plugin.Maui.Spine.Services;

/// <summary>
/// The way back from a tab that code switched to: the tab that switch left. It holds while the tab that was
/// switched to is the one shown, and is forgotten once it has been used.
/// </summary>
internal sealed class TabReturn
{
    private Type? _from;
    private Type? _to;

    /// <summary>Code switched from <paramref name="from"/> to <paramref name="to"/>. A switch to the tab already shown keeps what is remembered.</summary>
    public void Switched(Type? from, Type to)
    {
        if (from is null || from == to)
            return;

        _from = from;
        _to = to;
    }

    /// <summary>The tab to go back to from <paramref name="active"/>, or <see langword="null"/> when <paramref name="active"/> is not the tab code switched to.</summary>
    public Type? Target(Type? active) => _to is not null && _to == active ? _from : null;

    public void Clear() => _from = _to = null;
}
