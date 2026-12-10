using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Server;

/// <summary>Credentials and defaults for the APNs transport.</summary>
public sealed class ApplePushOptions
{
    /// <summary>The ten-character Apple Developer team id.</summary>
    public string? TeamId { get; set; }

    /// <summary>The ten-character id of the <c>.p8</c> auth key.</summary>
    public string? KeyId { get; set; }

    /// <summary>The contents of the <c>.p8</c> file, PEM and all.</summary>
    public string? PrivateKey { get; set; }

    /// <summary>The app's bundle id, which is also the default <c>apns-topic</c>.</summary>
    public string? BundleId { get; set; }

    /// <summary>
    /// Which APNs host to use. <see cref="ApnsEnvironment.PerInstallation"/>, the default, trusts
    /// what each installation reported when it registered.
    /// </summary>
    public ApnsEnvironment Environment { get; set; } = ApnsEnvironment.PerInstallation;

    /// <summary>
    /// The environment a channel request or a broadcast goes to. A device push reads it from the
    /// installation; these have none, so it is the one asked for, or <see cref="Environment"/>.
    /// </summary>
    internal ApnsEnvironment ChannelEnvironment(ApnsEnvironment? requested) => (requested ?? Environment) switch
    {
        ApnsEnvironment.PerInstallation when requested is null => throw new InvalidOperationException(
            "A channel belongs to one APNs environment and Environment is PerInstallation, so say which: pass Sandbox or Production."),
        ApnsEnvironment.PerInstallation => throw new ArgumentException(
            "A channel belongs to Sandbox or Production, not PerInstallation.", nameof(requested)),
        var environment => environment,
    };

    internal void Validate()
    {
        Require(TeamId, nameof(TeamId));
        Require(KeyId, nameof(KeyId));
        Require(PrivateKey, nameof(PrivateKey));
        Require(BundleId, nameof(BundleId));

        static void Require(string? value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"AddSpinePushNotifications: Apple.{name} is required when Apple(...) is configured.");
        }
    }
}

/// <summary>Credentials for the FCM transport.</summary>
public sealed class AndroidPushOptions
{
    /// <summary>The contents of the Firebase service account JSON file.</summary>
    public string? ServiceAccountJson { get; set; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(ServiceAccountJson))
            throw new InvalidOperationException(
                $"AddSpinePushNotifications: Android.{nameof(ServiceAccountJson)} is required when Android(...) is configured.");
    }
}

/// <summary>Credentials for the WNS transport: an Entra ID app registration (§9.3).</summary>
public sealed class WindowsPushOptions
{
    /// <summary>The registration's Directory (tenant) ID.</summary>
    public string? TenantId { get; set; }

    /// <summary>The registration's Application (client) ID — the Azure AppId.</summary>
    public string? ClientId { get; set; }

    /// <summary>A client secret of the registration.</summary>
    public string? ClientSecret { get; set; }

    internal void Validate()
    {
        Require(TenantId, nameof(TenantId));
        Require(ClientId, nameof(ClientId));
        Require(ClientSecret, nameof(ClientSecret));

        static void Require(string? value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"AddSpinePushNotifications: Windows.{name} is required when Windows(...) is configured.");
        }
    }
}

/// <summary>How Spine.PushNotifications behaves on this server.</summary>
public class SpinePushNotificationsServerOptions
{
    /// <summary>The APNs settings, or <see langword="null"/> when Apple is not configured.</summary>
    public ApplePushOptions? AppleOptions { get; private set; }

    /// <summary>The FCM settings, or <see langword="null"/> when Android is not configured.</summary>
    public AndroidPushOptions? AndroidOptions { get; private set; }

    /// <summary>The WNS settings, or <see langword="null"/> when Windows is not configured.</summary>
    public WindowsPushOptions? WindowsOptions { get; private set; }

    /// <summary>
    /// Narrows the tags a client is allowed to register. Runs on every registration; whatever it
    /// returns is what gets stored. Leave unset to accept the client's tags as they are.
    /// </summary>
    /// <example>
    /// <code>
    /// o.AllowTags = (installation, tags) =>
    ///     tags.Where(t => !t.StartsWith("user:") || t == $"user:{installation.UserId}");
    /// </code>
    /// </example>
    public Func<PushInstallation, IEnumerable<string>, IEnumerable<string>>? AllowTags { get; set; }

    /// <summary>
    /// Narrows the tags further with a check that has to wait, such as a purchase ledger: a tag that costs money is kept
    /// only for an installation that paid for it. Runs after <see cref="AllowTags"/>, on what that kept.
    /// </summary>
    /// <example>
    /// <code>
    /// o.AllowTagsAsync = async (installation, tags, ct) =>
    ///     await ledger.IsActiveAsync(CallerKeys.Installation(installation.Id), AppPurchase.Pro, ct)
    ///         ? tags
    ///         : tags.Where(t => t != "pro");
    /// </code>
    /// </example>
    public Func<PushInstallation, IReadOnlyList<string>, CancellationToken, ValueTask<IEnumerable<string>>>? AllowTagsAsync { get; set; }

    /// <summary>
    /// Decides whether a registration request is allowed. Authentication is the backend's business;
    /// the client sends whatever <c>AuthorizationHeader</c> it was given. Unset means every request
    /// is accepted, which is only reasonable behind another gate.
    /// </summary>
    public Func<HttpRequest, ValueTask<bool>>? Authenticate { get; set; }

    /// <summary>
    /// Says which signed-in user a registration belongs to, from the request rather than the body. When set, the
    /// installation's <c>UserId</c> is replaced with the answer and its <c>user:</c> tags with <c>user:&lt;id&gt;</c>
    /// (or none for a request without a user), so <c>PushTarget.User(id)</c> reaches only devices that signed in as
    /// that user. Unset, the body's <c>UserId</c> and tags are stored as sent.
    /// </summary>
    /// <example>
    /// <code>
    /// o.UserId = request => request.GetSpineUserIdAsync();   // Plugin.Maui.Spine.Server.Authentication
    /// </code>
    /// </example>
    public Func<HttpRequest, ValueTask<string?>>? UserId { get; set; }

    internal Func<IServiceProvider, IPushInstallationStore>? StoreFactory { get; private set; }

    /// <summary>Configures the APNs transport.</summary>
    /// <param name="configure">Sets team, key, bundle and environment.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions Apple(Action<ApplePushOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        AppleOptions ??= new ApplePushOptions();
        configure(AppleOptions);
        return this;
    }

    /// <summary>Configures the FCM transport.</summary>
    /// <param name="configure">Sets the service account.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions Android(Action<AndroidPushOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        AndroidOptions ??= new AndroidPushOptions();
        configure(AndroidOptions);
        return this;
    }

    /// <summary>Configures the WNS transport.</summary>
    /// <param name="configure">Sets the Entra tenant, client id and secret.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions Windows(Action<WindowsPushOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        WindowsOptions ??= new WindowsPushOptions();
        configure(WindowsOptions);
        return this;
    }

    /// <summary>Keeps the register in the process. For tests and sample servers.</summary>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions UseInMemoryStore()
    {
        StoreFactory = _ => new InMemoryPushInstallationStore();
        return this;
    }

    /// <summary>Keeps the register in Azure Table Storage.</summary>
    /// <param name="connectionString">The storage account; <c>UseDevelopmentStorage=true</c> for Azurite.</param>
    /// <param name="prefix">Prepended to both table names, so several apps can share an account.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions UseAzureTableStore(string connectionString, string prefix = "SpinePush")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        StoreFactory = sp => new AzureTablePushInstallationStore(connectionString, prefix, sp.GetService<TimeProvider>());
        return this;
    }

    /// <summary>Uses a register of your own.</summary>
    /// <param name="factory">Builds the store from the application's services.</param>
    /// <returns>The same options, for chaining.</returns>
    public SpinePushNotificationsServerOptions UseStore(Func<IServiceProvider, IPushInstallationStore> factory)
    {
        StoreFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    internal void Validate()
    {
        // No platform configured is allowed: the register and the endpoints work without a transport,
        // and a server that only registers devices — during development, or one process registering
        // while another sends — is a real shape. Sending then reaches nobody and says so, since
        // PushResult lists no deliveries.
        AppleOptions?.Validate();
        AndroidOptions?.Validate();
        WindowsOptions?.Validate();

        if (StoreFactory is null)
            throw new InvalidOperationException("AddSpinePushNotifications: pick a register with UseInMemoryStore() or UseStore(...).");
    }

    /// <summary>The tags <paramref name="requested"/> reduced to what <see cref="AllowTags"/> and <see cref="AllowTagsAsync"/> permit.</summary>
    internal async ValueTask<IReadOnlyList<string>> FilterTagsAsync(PushInstallation installation, IEnumerable<string> requested, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> tags = AllowTags is null ? requested.ToList() : AllowTags(installation, requested).ToList();
        return AllowTagsAsync is null ? tags : (await AllowTagsAsync(installation, tags, cancellationToken)).ToList();
    }
}

/// <summary>The old name of <see cref="SpinePushNotificationsServerOptions"/>.</summary>
[Obsolete("Renamed SpinePushNotificationsServerOptions: the app's options have the name SpinePushNotificationsOptions too. The old name is removed in a later release.")]
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public sealed class SpinePushNotificationsOptions : SpinePushNotificationsServerOptions;
