using System.ComponentModel;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The old name of <see cref="PageEdges"/>, kept for one release so that
/// <c>SafeAreaEdges = SafeAreaEdges.Top</c> in an attribute still compiles.
/// </summary>
/// <remarks>
/// The name clashed with MAUI's <c>Microsoft.Maui.SafeAreaEdges</c>. The properties that take the value keep
/// their names; only the type's name changed. A variable, parameter or property declared with the old name
/// has to say <see cref="PageEdges"/>: a static class cannot be a type of one.
/// </remarks>
[Obsolete("Renamed PageEdges: write PageEdges.Top where this says SafeAreaEdges.Top. The old name goes in the release after next.")]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class SafeAreaEdges
{
    /// <inheritdoc cref="PageEdges.None"/>
    public const PageEdges None = PageEdges.None;

    /// <inheritdoc cref="PageEdges.Top"/>
    public const PageEdges Top = PageEdges.Top;

    /// <inheritdoc cref="PageEdges.Bottom"/>
    public const PageEdges Bottom = PageEdges.Bottom;

    /// <inheritdoc cref="PageEdges.Left"/>
    public const PageEdges Left = PageEdges.Left;

    /// <inheritdoc cref="PageEdges.Right"/>
    public const PageEdges Right = PageEdges.Right;

    /// <inheritdoc cref="PageEdges.All"/>
    public const PageEdges All = PageEdges.All;
}
