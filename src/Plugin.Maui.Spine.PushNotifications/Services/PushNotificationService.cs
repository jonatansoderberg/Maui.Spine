using AsyncAwaitBestPractices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Spine.Authentication;
using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.PushNotifications.Services;

/// <summary>
/// The shared half of the client: the installation id, the tags, and the decision of when the
/// backend actually needs to hear from us.
/// </summary>
internal sealed class PushNotificationService : IPushNotificationService
{
    private readonly IPushPlatform platform;
    private readonly PushRegistrationClient client;
    private readonly SpinePushNotificationsOptions options;
    private readonly IServiceProvider services;
    private readonly ILogger<PushNotificationService> logger;

    /// <param name="platform">The platform's answers.</param>
    /// <param name="client">The backend.</param>
    /// <param name="options">The app's settings.</param>
    /// <param name="services">Used to reach <see cref="ILiveActivityService"/> when Widgets is installed.</param>
    /// <param name="logger">Where failures are reported.</param>
    /// <param name="timeProvider">The clock the confirm window is measured against.</param>
    internal PushNotificationService(
        IPushPlatform platform,
        PushRegistrationClient client,
        SpinePushNotificationsOptions options,
        IServiceProvider services,
        ILogger<PushNotificationService> logger,
        TimeProvider? timeProvider = null)
    {
        this.platform = platform;
        this.client = client;
        this.options = options;
        this.services = services;
        this.logger = logger;
        _time = timeProvider ?? TimeProvider.System;
        _switch = new(() => Preferences.Default.Get(OffKey, false), off => Preferences.Default.Set(OffKey, off), () => platform.Status);
        _switch.Changed += () =>
        {
            if (MainThread.IsMainThread) Changed?.Invoke();
            else MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke());
        };

        // The token does not exist when registration is asked for: on Apple it arrives in a delegate
        // method some time after RegisterForRemoteNotifications returns, and on Android Firebase may
        // rotate it whenever it likes. Without this the first launch never reaches the backend.
        platform.HandleChanged += _ => RefreshAsync().SafeFireAndForget();

        // The same problem one level up: a Live Activity is addressed by its own token, which lives
        // and dies with the activity. Without this the backend holds a token for an activity that
        // has been replaced, and a send to it is accepted by APNs and dropped — no error, nothing
        // shown, nothing to search for.
        // The channels follow the activities too: on Android an activity on a broadcast channel is
        // reached through the channel's FCM topic, which the app subscribes to only while one runs.
        if (services.GetService(typeof(ILiveActivityService)) is ILiveActivityService activities)
            activities.ActivitiesChanged += () =>
            {
                RefreshAsync().SafeFireAndForget();
                platform.FollowChannelsAsync(activities.Active.Select(a => a.Channel).OfType<string>().ToHashSet()).SafeFireAndForget();
            };

        // And for widgets on iOS 26: the extension's push token arrives after launch, and rotates. A
        // backend holding an old one sends widget pushes that APNs accepts and nothing reloads.
        if (services.GetService(typeof(IWidgetService)) is IWidgetService widgets)
            widgets.PushTokenChanged += () => RefreshAsync().SafeFireAndForget();

        // Signed in or out: the backend takes the user from the token (SpinePushNotificationsOptions.UserId on the
        // server), so the device registers again even though nothing in the installation itself changed.
        if (options.AuthorizationHeader is null && services.GetService(typeof(ISignedInSession)) is ISignedInSession session)
            session.Changed += (_, _) => RefreshAsync(force: true).SafeFireAndForget();
    }

    private const string InstallationIdKey = SpineInstallation.IdKey;
    private const string TagsKey = "spine.push.tags";
    private const string FingerprintKey = "spine.push.fingerprint";
    private const string SentAtKey = "spine.push.sent-at";
    private const string OffKey = "spine.push.off";

    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly PushSwitch _switch;

    private PushRegistrationResult _lastResult = PushRegistrationResult.Unchanged;
    private DateTimeOffset? _lastAttemptAt;
    private string[] _tags = ReadTags();

    /// <inheritdoc />
    public PushStatus Status => platform.Status;

    /// <inheritdoc />
    public bool IsOn => _switch.IsOn;

    /// <inheritdoc />
    public event Action? Changed;

    /// <inheritdoc />
    public Task<bool> SetIsOnAsync(bool isOn, CancellationToken cancellationToken = default) =>
        _switch.SetAsync(isOn, () => RequestPermissionAsync(cancellationToken), () => UnregisterAsync(cancellationToken));

    /// <summary>Reads the permission again; called when the app comes back to the foreground.</summary>
    internal void CheckSwitch() => _switch.Check();

    /// <inheritdoc />
    public string? Token => platform.Handle;

    /// <inheritdoc />
    public IReadOnlyList<string> Tags => _tags;

    /// <inheritdoc />
    public bool IsRegistered =>
        options.Backend is not null &&
        platform.Status is PushStatus.Authorized or PushStatus.Provisional &&
        platform.Handle is not null &&
        Preferences.Default.Get(FingerprintKey, "").Length > 0;

    /// <inheritdoc />
    public async Task<string> GetInstallationIdAsync()
    {
        if (await SecureStorage.Default.GetAsync(InstallationIdKey) is { Length: > 0 } existing)
            return existing;

        var created = Guid.NewGuid().ToString("N");
        await SecureStorage.Default.SetAsync(InstallationIdKey, created);
        return created;
    }

    /// <inheritdoc />
    public async Task<PushStatus> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        var status = await platform.RequestPermissionAsync(options.Permission, cancellationToken);
        if (status is PushStatus.Authorized or PushStatus.Provisional)
            await RefreshAsync(force: false, cancellationToken);

        _switch.Check();
        return status;
    }

    /// <inheritdoc />
    public Task<PushRegistrationResult> SetTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return ApplyTagsAsync([.. tags.Distinct(StringComparer.Ordinal)], cancellationToken);
    }

    /// <inheritdoc />
    public Task<PushRegistrationResult> AddTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return ApplyTagsAsync([.. _tags.Concat(tags).Distinct(StringComparer.Ordinal)], cancellationToken);
    }

    /// <inheritdoc />
    public Task<PushRegistrationResult> RemoveTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tags);
        var removing = tags.ToHashSet(StringComparer.Ordinal);
        return ApplyTagsAsync([.. _tags.Where(t => !removing.Contains(t))], cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PushRegistrationResult> RefreshAsync(
        bool force = false, CancellationToken cancellationToken = default)
    {
        if (options.Backend is null) return Record(PushRegistrationResult.NoBackend);

        if (_switch.IsTurnedOff)
        {
            // The delete that turned push off may not have reached the backend; it is tried again from here,
            // which runs at every launch, return to the foreground and token change.
            if (Preferences.Default.Get(FingerprintKey, "").Length > 0)
                await UnregisterAsync(cancellationToken);

            return Record(PushRegistrationResult.TurnedOff);
        }

        if (platform.Handle is null) return Record(PushRegistrationResult.NoToken);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var installation = await BuildAsync(cancellationToken);
            // The signed-in user is part of what the backend holds (it tags the device from the token), so a sign-out
            // that failed to reach it is tried again on the next refresh instead of looking unchanged.
            var fingerprint = Fingerprint(installation)
                + (services.GetService(typeof(ISignedInSession)) is ISignedInSession { UserId: { } user } ? $"|{user}" : "");
            var now = _time.GetUtcNow();

            if (!force && fingerprint == Preferences.Default.Get(FingerprintKey, "") && !NeedsConfirming(now))
                return Record(PushRegistrationResult.Unchanged);

            if (!await client.UpsertAsync(installation, cancellationToken))
            {
                // Everything the backend sends stops here, and nothing on the wire says so: the sender
                // is told its push went out, and the device is simply quiet.
                logger.LogWarning("Spine.PushNotifications: {Backend} did not take the registration; this device gets no push until one goes through.", options.Backend);
                return Record(PushRegistrationResult.Failed);
            }

            Preferences.Default.Set(FingerprintKey, fingerprint);
            Preferences.Default.Set(SentAtKey, now.ToUnixTimeSeconds());
            return Record(PushRegistrationResult.Sent);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public PushRegistrationStatus LastRegistration => new(_lastResult, _lastAttemptAt, LastSuccess());

    /// <inheritdoc />
    public event Action<PushRegistrationStatus>? RegistrationChanged;

    private PushRegistrationResult Record(PushRegistrationResult result)
    {
        var before = LastRegistration;
        _lastResult = result;
        _lastAttemptAt = _time.GetUtcNow();

        var status = LastRegistration;
        if (status != before)
        {
            if (MainThread.IsMainThread) RegistrationChanged?.Invoke(status);
            else MainThread.BeginInvokeOnMainThread(() => RegistrationChanged?.Invoke(status));
        }
        return result;
    }

    private DateTimeOffset? LastSuccess() =>
        Preferences.Default.Get(SentAtKey, 0L) is var sentAt && sentAt > 0 ? DateTimeOffset.FromUnixTimeSeconds(sentAt) : null;

    /// <inheritdoc />
    public async Task UnregisterAsync(CancellationToken cancellationToken = default)
    {
        if (options.Backend is null) return;

        var id = await GetInstallationIdAsync();
        var deleted = await client.DeleteAsync(id, cancellationToken);

        // Turned off by the user and still held by the backend: the fingerprint stays, so the next refresh
        // tries the delete again instead of leaving the device registered.
        if (!deleted && _switch.IsTurnedOff)
            return;

        Preferences.Default.Remove(FingerprintKey);
        Preferences.Default.Remove(SentAtKey);
    }

    /// <inheritdoc />
    public Task OpenSettingsAsync() => platform.OpenSettingsAsync();

    private async Task<PushRegistrationResult> ApplyTagsAsync(string[] tags, CancellationToken cancellationToken)
    {
        _tags = tags;
        Preferences.Default.Set(TagsKey, JsonSerializer.Serialize(tags));
        return await RefreshAsync(force: false, cancellationToken);
    }

    /// <summary>Whether the registration is old enough that it is worth confirming again.</summary>
    private bool NeedsConfirming(DateTimeOffset now)
    {
        var sentAt = Preferences.Default.Get(SentAtKey, 0L);
        return sentAt == 0 || now - DateTimeOffset.FromUnixTimeSeconds(sentAt) >= options.Confirm;
    }

    /// <summary>Everything the backend should know about this device right now.</summary>
    internal async Task<PushInstallation> BuildAsync(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();

        return new PushInstallation
        {
            Id = await GetInstallationIdAsync(),
            Platform = platform.Platform,
            Handle = platform.Handle ?? "",
            Environment = platform.Environment,
            Tags = [.. _tags, .. PlatformTags()],
            AppVersion = AppInfo.Current.VersionString,
            OsVersion = DeviceInfo.Current.VersionString,
            LiveActivities = await LiveActivityTokensAsync(cancellationToken),
            WidgetToken = (services.GetService(typeof(IWidgetService)) as IWidgetService)?.PushToken,
            UpdatedAt = now,
            ExpiresAt = now + options.Expiry,
        };
    }

    /// <summary>The tags Spine sets itself, so a sender can address a platform or an app version.</summary>
    internal IEnumerable<string> PlatformTags() =>
    [
        $"platform:{platform.Platform.ToString().ToLowerInvariant()}",
        $"os:{DeviceInfo.Current.Platform.ToString().ToLowerInvariant()}",
        $"app:{AppInfo.Current.VersionString}",
    ];

    private async Task<LiveActivityTokens?> LiveActivityTokensAsync(CancellationToken cancellationToken)
    {
        // Only present when the app also uses Plugin.Maui.Spine.Widgets; the interface lives in Common,
        // so this package does not have to reference that one.
        if (services.GetService(typeof(ILiveActivityService)) is not ILiveActivityService activities) return null;

        try
        {
            var pushToStart = await activities.GetPushToStartTokenAsync(cancellationToken);
            var running = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var activity in activities.Active)
            {
                if (activity.IsEnded) continue;
                if (await activity.GetPushTokenAsync(cancellationToken) is { Length: > 0 } token)
                    running[activity.Kind] = token;
            }

            var templates = activities.Templates;
            return pushToStart is null && running.Count == 0 && templates.Count == 0
                ? null
                : new LiveActivityTokens { PushToStart = pushToStart, Activities = running, Templates = templates };
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogDebug(e, "Spine.PushNotifications: could not read the Live Activity tokens.");
            return null;
        }
    }

    /// <summary>
    /// A hash of everything worth telling the backend about. Registration is skipped when it has not
    /// moved, so a foreground does not mean a request. <c>UpdatedAt</c> and <c>ExpiresAt</c> are left
    /// out on purpose — they change on every build and would defeat the whole point.
    /// </summary>
    internal static string Fingerprint(PushInstallation installation)
    {
        var text = string.Join('\n',
            installation.Id,
            installation.Platform,
            installation.Handle,
            installation.Environment,
            string.Join(',', installation.Tags.OrderBy(t => t, StringComparer.Ordinal)),
            installation.AppVersion,
            installation.OsVersion,
            installation.WidgetToken,
            installation.LiveActivities?.PushToStart,
            string.Join(',', (installation.LiveActivities?.Activities ?? new Dictionary<string, string>())
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => $"{p.Key}={p.Value}")),
            // A new template is worth a registration of its own: until then the server sends this phone the layout.
            string.Join(',', (installation.LiveActivities?.Templates ?? []).Order(StringComparer.Ordinal)));

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static string[] ReadTags()
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(Preferences.Default.Get(TagsKey, "[]")) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
