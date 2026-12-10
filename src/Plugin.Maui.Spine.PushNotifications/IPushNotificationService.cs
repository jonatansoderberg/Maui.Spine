namespace Plugin.Maui.Spine.PushNotifications;

/// <summary>Whether the app may notify.</summary>
public enum PushStatus
{
    /// <summary>The user has not been asked.</summary>
    NotDetermined,

    /// <summary>The user said no, or turned notifications off later.</summary>
    Denied,

    /// <summary>The user said yes.</summary>
    Authorized,

    /// <summary>Granted quietly: notifications arrive in the Notification Center without interrupting.</summary>
    Provisional,

    /// <summary>This platform has no push, or the app was not built for it.</summary>
    Unsupported,
}

/// <summary>What came of asking the backend to take this installation.</summary>
public enum PushRegistrationResult
{
    /// <summary>The backend accepted the registration.</summary>
    Sent,

    /// <summary>Nothing had changed since last time and the confirm window had not run out.</summary>
    Unchanged,

    /// <summary>No backend is configured, so there is nothing to register with.</summary>
    NoBackend,

    /// <summary>The platform has not issued a token yet, so there is nothing to register.</summary>
    NoToken,

    /// <summary>The backend refused the registration, or could not be reached.</summary>
    Failed,

    /// <summary>
    /// Nothing was sent: the user turned push off in the app (<see cref="IPushNotificationService.IsOn"/>), and the
    /// device is unregistered until they turn it on again.
    /// </summary>
    TurnedOff,
}

/// <summary>
/// How the last registration went, and when the backend last accepted one. A device the backend does
/// not have is quiet rather than loud — no notification, no Live Activity started by push, no widget
/// reload — while the sender is told the push went out, so an app that cares should say so.
/// </summary>
/// <param name="Result">What came of the last attempt. <see cref="PushRegistrationResult.Unchanged"/> before the first one in a session.</param>
/// <param name="AttemptedAt">When that attempt was made; <see langword="null"/> when none has been in this session.</param>
/// <param name="SucceededAt">When the backend last accepted a registration, across launches; <see langword="null"/> when it never has.</param>
public readonly record struct PushRegistrationStatus(
    PushRegistrationResult Result,
    DateTimeOffset? AttemptedAt,
    DateTimeOffset? SucceededAt)
{
    /// <summary>Whether the last attempt could not be delivered, which leaves the backend with what it had before.</summary>
    public bool HasFailed => Result == PushRegistrationResult.Failed;
}

/// <summary>The app's view of its own push registration.</summary>
public interface IPushNotificationService
{
    /// <summary>Whether the app may notify, as of the last time the platform was asked.</summary>
    PushStatus Status { get; }

    /// <summary>
    /// Whether this platform has push at all: <see langword="true"/> on iOS, Mac Catalyst and Android. On
    /// Windows only when <see cref="SpinePushNotificationsOptions.Windows"/> has a remote id and the Windows App
    /// SDK supports push for the process — not self-contained, not elevated; otherwise <see cref="Status"/>
    /// is <see cref="PushStatus.Unsupported"/> and the log says why. Whether the user allows notifications
    /// is <see cref="Status"/>, which can change.
    /// </summary>
    bool IsSupported => Status != PushStatus.Unsupported;

    /// <summary>
    /// The APNs device token, FCM registration token or WNS channel URI this installation is reached
    /// through, and the one thing a registration cannot go out without. <see langword="null"/> until the
    /// platform has issued one — which on Apple is some time after permission is granted, on Android means
    /// Firebase has not accepted the app's <c>google-services.json</c>, and on Windows means WNS has not
    /// given a channel (the log has the HRESULT).
    /// </summary>
    string? Token { get; }

    /// <summary>
    /// This installation's id, stable across launches and token changes. Generated on first use and
    /// kept in secure storage.
    /// </summary>
    Task<string> GetInstallationIdAsync();

    /// <summary>The tags this installation is registered with, as the app last set them.</summary>
    IReadOnlyList<string> Tags { get; }

    /// <summary>
    /// Whether the backend has this installation: permission granted, a token in hand, and a
    /// registration it accepted. An app that also notifies locally can use this to decide which
    /// half sends what, without notifying twice or not at all.
    /// </summary>
    bool IsRegistered { get; }

    /// <summary>
    /// How the last registration went. Unlike <see cref="IsRegistered"/>, which reads what the last
    /// accepted registration left behind, this says what happened the last time the app tried.
    /// </summary>
    PushRegistrationStatus LastRegistration { get; }

    /// <summary>Raised when <see cref="LastRegistration"/> changes, on the thread the registration ran on.</summary>
    event Action<PushRegistrationStatus>? RegistrationChanged;

    /// <summary>
    /// The switch a settings page shows: whether this device gets push. <see langword="true"/> when the system
    /// allows notifications (<see cref="Status"/> is <see cref="PushStatus.Authorized"/> or
    /// <see cref="PushStatus.Provisional"/>) and the user has not turned push off with <see cref="SetIsOnAsync"/>.
    /// </summary>
    bool IsOn => Status is PushStatus.Authorized or PushStatus.Provisional;

    /// <summary>
    /// Turns push on or off for this device, as the user's own choice. On: asks for the permission when it has not
    /// been asked for, and registers the device. Off: unregisters the device and remembers the choice, so a new
    /// token, a sign-in or the next launch does not register it again.
    /// </summary>
    /// <returns>
    /// <see cref="IsOn"/> afterwards. <see langword="false"/> after turning on means the system does not allow
    /// notifications (<see cref="Status"/> is <see cref="PushStatus.Denied"/>): only the system's settings can
    /// change that, and <see cref="OpenSettingsAsync"/> opens them.
    /// </returns>
    async Task<bool> SetIsOnAsync(bool isOn, CancellationToken cancellationToken = default)
    {
        if (isOn)
            await RequestPermissionAsync(cancellationToken);
        else
            await UnregisterAsync(cancellationToken);

        return IsOn;
    }

    /// <summary>
    /// Raised on the UI thread when <see cref="IsOn"/> or <see cref="Status"/> changes: after
    /// <see cref="SetIsOnAsync"/> and <see cref="RequestPermissionAsync"/>, and when the app comes back to the
    /// foreground with another permission than it left with (the user changed it in the system's settings).
    /// </summary>
    event Action? Changed { add { } remove { } }

    /// <summary>Asks the user for permission, if they have not been asked.</summary>
    /// <param name="cancellationToken">Cancels the wait for an answer.</param>
    /// <returns>The status afterwards.</returns>
    Task<PushStatus> RequestPermissionAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the tags and registers if anything changed.</summary>
    /// <param name="tags">The complete set of tags the app wants.</param>
    /// <param name="cancellationToken">Cancels the registration.</param>
    /// <returns>What came of registering them. Tags are kept locally either way.</returns>
    Task<PushRegistrationResult> SetTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default);

    /// <summary>Adds tags to the ones already set.</summary>
    /// <param name="tags">The tags to add.</param>
    /// <param name="cancellationToken">Cancels the registration.</param>
    /// <returns>What came of registering them. Tags are kept locally either way.</returns>
    Task<PushRegistrationResult> AddTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default);

    /// <summary>Removes tags from the ones already set.</summary>
    /// <param name="tags">The tags to remove.</param>
    /// <param name="cancellationToken">Cancels the registration.</param>
    /// <returns>What came of registering them. Tags are kept locally either way.</returns>
    Task<PushRegistrationResult> RemoveTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends the registration to the backend if anything changed since last time — token, tags,
    /// versions, Live Activity tokens — and once every <see cref="SpinePushNotificationsOptions.Confirm"/>
    /// regardless, so the server can see it is alive. Called at launch and on every foreground.
    /// </summary>
    /// <param name="force">
    /// Sends even when nothing changed. For the case the fingerprint cannot see: a register that
    /// lost the row. Nothing on the wire tells a device it is no longer registered, so an app that
    /// offers the user a "register again" needs a way past the skip.
    /// </param>
    /// <param name="cancellationToken">Cancels the registration.</param>
    /// <returns>What came of it, so a caller can tell "nothing to do" from "could not".</returns>
    Task<PushRegistrationResult> RefreshAsync(bool force = false, CancellationToken cancellationToken = default);

    /// <summary>Removes the registration from the backend. The app stops receiving push.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task UnregisterAsync(CancellationToken cancellationToken = default);

    /// <summary>Opens the system settings page where the user can turn notifications back on.</summary>
    Task OpenSettingsAsync();
}
