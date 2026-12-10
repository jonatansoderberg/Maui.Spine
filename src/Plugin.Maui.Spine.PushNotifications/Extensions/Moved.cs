using System.ComponentModel;

namespace Plugin.Maui.Spine.PushNotifications.Extensions;

/// <summary>
/// Keeps <c>using Plugin.Maui.Spine.PushNotifications.Extensions;</c> compiling: <see cref="SpinePushNotificationsExtensions"/>, the only type of
/// this namespace, moved to <c>Plugin.Maui.Spine.PushNotifications</c>, and the package adds it to the app's global usings.
/// </summary>
[Obsolete("UseSpinePushNotifications moved to Plugin.Maui.Spine.PushNotifications: delete the using of Plugin.Maui.Spine.PushNotifications.Extensions. The namespace is removed in a later release.")]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class Moved;
