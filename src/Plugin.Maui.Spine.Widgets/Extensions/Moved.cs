using System.ComponentModel;

namespace Plugin.Maui.Spine.Widgets.Extensions;

/// <summary>
/// Keeps <c>using Plugin.Maui.Spine.Widgets.Extensions;</c> compiling: <see cref="SpineWidgetsExtensions"/>, the only type of
/// this namespace, moved to <c>Plugin.Maui.Spine.Widgets</c>, and the package adds it to the app's global usings.
/// </summary>
[Obsolete("UseSpineWidgets moved to Plugin.Maui.Spine.Widgets: delete the using of Plugin.Maui.Spine.Widgets.Extensions. The namespace is removed in a later release.")]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class Moved;
