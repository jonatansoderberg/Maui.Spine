using MauiSpineSampleApp.Resources.Styles;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Spine.AI;
using Plugin.Maui.Spine.Authentication;
using Plugin.Maui.Spine.Biometrics;
using Plugin.Maui.Spine.Purchases;
using Plugin.Maui.Spine.Purchases.RevenueCat;
using MauiSpineSampleApp.Pages.Purchases;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.PushNotifications;
using Plugin.Maui.Spine.PushNotifications.Extensions;
using Plugin.Maui.Spine.Svg;
using Plugin.Maui.Spine.Voice;
using Plugin.Maui.Spine.Widgets.Extensions;

namespace MauiSpineSampleApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            // UseSpine registers every Spine package the app references (AnimatedLabel, Widgets, …);
            // a package's own call is only needed to change its options, before or after UseSpine.
            // Reading.layout.xml as a template on the device, so a push to the reading's activity can carry its values alone.
            .UseSpineWidgets(options => options.Templates.Add(MauiSpineSampleApp.Widgets.Layouts.ReadingLayout.Template))
            .UseSpineSvgIcon(options =>
            {
                options.PaddingPercent = -0.08f;
                options.LineWidthScale = 1.4f;
            })
            .UseSpine(options =>
            {
                options.Shortcuts.UseHandler<ShortcutHandler>();
                // Links (docs/wiki/links.md): spineshowcase://room/kitchen, a notification's route "room/kitchen" and
                // ISpineLinks.OpenAsync("/room/kitchen") all open the room's page; spineshowcase://sample/Rows a sample.
                options.Links.OpenWith<Pages.SearchableItems.RoomPage, Pages.SearchableItems.RoomId>("/room/{id}", link => new(link.Get<string>("id")));
                options.Links.Map("/sample/{title}", link => Pages.MainPageViewModel.OpenSampleAsync(link.Get<string>("title")));
                options.Theme.UseTokens<LightTokens, DarkTokens>();
                options.RegionDefaults.IsTitleBarVisible = false;
                options.RegionDefaults.IsHeaderBarVisible = true;
                options.Haptics.TabSwitch = Haptic.Selection;
                options.Haptics.SheetDetent = Haptic.Selection;
                options.Haptics.DismissBlocked = Haptic.Warning;
                // The Sign-in page: the Showcase server's /auth. Apple needs the capability, so it is on only in a build
                // with SpineSignInWithApple=true; the device registers for push as the signed-in user.
                options.AddAuthentication(a =>
                {
                    a.Server = new Uri(SampleServer, "auth");
                    a.AddEmailPassword();
                    a.CallbackScheme = "se.cosmomedia.spineshowcase";
#if SPINE_SIGN_IN_WITH_APPLE
                    a.AddApple();
#endif
#if SPINE_SIGN_IN_WITH_GOOGLE
                    a.AddGoogle(g => g.ServerClientId = BuildSetting("SpineGoogleServerClientId"));
#endif
#if SPINE_SIGN_IN_WITH_MICROSOFT
                    a.AddMicrosoft(m => m.ClientId = BuildSetting("SpineMicrosoftClientId"));
#endif
#if SPINE_PASSKEYS
                    a.AddPasskeys();
#endif
#if (SPINE_SIGN_IN_WITH_GOOGLE || SPINE_SIGN_IN_WITH_MICROSOFT) && !SPINE_SIGN_IN_WITH_APPLE
                    a.AppleNotRequired = true;   // the Showcase's App ID has no Sign in with Apple yet; an App Store app adds AddApple()
#endif
                    a.LinkPushNotifications = true;
                });
                options.Windows.Backdrop = WindowBackdrop.Mica;
                options.Windows.BottomSheetBackdrop = WindowBackdrop.Acrylic;
                // The tray icon, close to background and the smallest window: once, for Windows and the Mac.
                options.Desktop.ShowTrayIcon = true;
                options.Desktop.TrayIconSvg = "spinelogo.svg";
                options.Desktop.CloseToBackground = true;
                options.Desktop.MinWidth = 400;
                options.Desktop.MinHeight = 400;
                // A phone-shaped window on Windows; the Mac keeps the size macOS gives a new window, unless a check
                // asks for one: `open --env SPINE_SHOWCASE_WINDOW=900x700`.
                options.Windows.InitialWidth = 500;
                options.Windows.InitialHeight = 800;
                options.Windows.ShowInTaskbar = true;
                if (Environment.GetEnvironmentVariable("SPINE_SHOWCASE_WINDOW")?.Split('x') is [var windowWidth, var windowHeight]
                    && int.TryParse(windowWidth, out var initialWidth) && int.TryParse(windowHeight, out var initialHeight))
                {
                    options.MacOS.InitialWidth = initialWidth;
                    options.MacOS.InitialHeight = initialHeight;
                }
                // A translucent window on Mac: `open --env SPINE_SHOWCASE_BACKDROP=acrylic` (or mica) to try it.
                options.MacOS.Backdrop = Environment.GetEnvironmentVariable("SPINE_SHOWCASE_BACKDROP")?.ToLowerInvariant() switch
                {
                    "acrylic" => WindowBackdrop.Acrylic,
                    "mica" => WindowBackdrop.Mica,
                    _ => WindowBackdrop.None,
                };
            })
            // The Push notifications page: the Showcase server's /push register. LinkPushNotifications above sends the
            // signed-in user with it, so the server in Azure reaches only that user's devices.
            .UseSpinePushNotifications(options =>
            {
                options.Backend = new Uri(SampleServer, "push/");

                // The Push notifications page's button asks, not the launch: the Showcase is about the API.
                options.Permission = PushPermission.WhenAsked;

                options.AddChannel("news", "News");
                options.AddChannel("alerts", "Important", PushChannelImportance.High);

                // Android's sound belongs to the channel, fixed when the channel is created, so the
                // Showcase's own sound gets a channel of its own.
                options.AddChannel("chime", "With sound", PushChannelImportance.High, sound: "ding");

                // The three shapes a button can take: one that opens the app, one that does its work
                // without it, and a reply.
                options.AddCategory("sample",
                    new PushAction("open", "Open the log"),
                    new PushAction("ack", "Acknowledge") { OpensApp = false },
                    new PushAction("reply", "Reply") { Reply = "Write something" });

                options.UseHandler<MauiSpineSampleApp.Push.ShowcasePushHandler>();
            })
            // The crest on the SVG Icons page has its own colours; its red gets an exact dark tone,
            // the rest the automatic one where an image turns AdjustColorsForDark on.
            .UseSpineEmbeddedSvgImages(options => options.DarkColors[Color.FromArgb("#D32F2F")] = Color.FromArgb("#C0605C"))
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("BrandonGrotesqueBlack.otf", "BrandonGrotesqueBlack");
                fonts.AddFont("BrandonGrotesqueLight.otf", "BrandonGrotesqueLight");
                fonts.AddFont("JosefinSans-Bold.ttf", "JosefinSansBold");
            });


        // The Biometrics page's app lock, behind the page's own switch.
        builder.UseSpineBiometrics(o => o.AppLock(a => a.IsEnabled = () => Preferences.Get(MauiSpineSampleApp.Pages.Biometrics.BiometricsPageViewModel.AppLockKey, false)));

        // The Purchases page: on RevenueCat when the build has its keys (-p:SpineRevenueCatAppleKey=…), on the test store
        // otherwise, with prices, a yearly period with a trial, and the paywall's text and links.
        var revenueCatApple = BuildSetting("SpineRevenueCatAppleKey");
        var revenueCatGoogle = BuildSetting("SpineRevenueCatGoogleKey");
        builder.UseSpinePurchases<ShowcasePurchase, ShowcaseProduct, ShowcaseCredit>(o =>
        {
            if ((OperatingSystem.IsAndroid() ? revenueCatGoogle : revenueCatApple).Length > 0 && !OperatingSystem.IsWindows())
            {
                o.UseRevenueCat(r =>
                {
                    r.AppleApiKey = revenueCatApple;
                    r.GoogleApiKey = revenueCatGoogle;
                });
                // Credits bought through RevenueCat land in the Showcase server's ledger through its webhook.
                o.Credits(c => c.Server = new Uri(SampleServer, "purchases"));
            }
            else
                o.UseTestStore(t => t
                    .Price(ShowcaseProduct.ProMonthly, 29)
                    .Price(ShowcaseProduct.ProYearly, 249)
                    .Period(ShowcaseProduct.ProYearly, StorePeriod.Year)
                    .Trial(ShowcaseProduct.ProYearly, StorePeriod.Days(7))
                    .Price(ShowcaseProduct.ProLifetime, 599)
                    .Price(ShowcaseProduct.Supporter, 49)
                    .Price(ShowcaseProduct.OneMatch, 12)
                    .Price(ShowcaseProduct.ThreeMatches, 29));

            o.Paywall(p => p
                .Offer(ShowcaseProduct.ProYearly, ShowcaseProduct.ProMonthly, ShowcaseProduct.ProLifetime, ShowcaseProduct.Supporter,
                    ShowcaseProduct.OneMatch, ShowcaseProduct.ThreeMatches)
                .Highlight(ShowcaseProduct.ProYearly)
                .Headline("Showcase Pro")
                .Subtitle("Everything the Showcase can do, and a thank-you to the developer.")
                .Feature("graph.svg", "Statistics", "A page behind [RequiresPurchase]")
                .Feature("share.svg", "Export", "A command behind a purchase")
                .Feature("energy.svg", "No limits")
                .For(ShowcasePurchase.Supporter, s => s
                    .Headline("Support the developer")
                    .Subtitle("A one-time thank-you. It unlocks nothing, it keeps the Showcase going.")
                    .Feature("heart.svg", "A thank-you banner", "Shown with {PurchaseActive}"))
                .ForCredit(ShowcaseCredit.LiveMatch, s => s
                    .Headline("Follow more matches live")
                    .Subtitle("Your free match is used. Buy matches one at a time, or get Pro and follow every match.")
                    .Feature("bell.svg", "Goals and periods as they happen"))
                .Terms(new Uri("https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/purchases.md#terms"))
                .Privacy(new Uri("https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/purchases.md#privacy")));

            // The Showcase sells nothing, so its TestFlight build may run on the test store.
            o.AllowTestStoreInRelease = true;
        });

        // The Sign-in page's calls to the sample server, with the access token.
        builder.Services.AddHttpClient("SampleApi", c => c.BaseAddress = SampleServer).AddSpineAuthentication();
        // Files the sample server hands out without sign-in (Kairo for the Avatars page).
        builder.Services.AddHttpClient("SampleServer", c => c.BaseAddress = SampleServer);

        // The AI client page: the Showcase server with its demo provider (samples/MauiSpineSampleApp.Server).
        // Android reaches it on localhost through adb reverse tcp:5100 tcp:5100.
        // The Voice chat page: the Showcase server's realtime Voice feature. A phone sets the Mac's address on the page.
        // Both send the Sign-in page's user, so the server's functions (get_my_bookings) know who is asking.
        builder.UseSpineVoice(o =>
        {
            o.SessionEndpoint = new Uri(SampleServer, "ai");
            o.AuthorizationHeader = SignedInHeaderAsync;
            // The Chat page's other way to talk: Claude answers (the server's Claude feature), the phone writes the user
            // down and reads the answer, and the server does either when the phone cannot.
            o.Pipeline("Claude", p =>
            {
                p.Language = "sv-SE";
                // A shorter pause ends the turn than the default 800 ms: the answer starts sooner, at the cost of cutting
                // off a user who stops to think.
                p.EndOfTurn = TimeSpan.FromMilliseconds(600);
                p.AddLocalSpeechToText().AddServerSpeechToText("Transcribe")
                    .AddChat("Claude")
                    .AddLocalTextToSpeech().AddServerTextToSpeech("ReadOpenAI");
            });
            o.Pipeline("ClaudeOpenAIVoice", p =>
            {
                p.Language = "sv-SE";
                // A shorter pause ends the turn than the default 800 ms: the answer starts sooner, at the cost of cutting
                // off a user who stops to think.
                p.EndOfTurn = TimeSpan.FromMilliseconds(600);
                p.AddLocalSpeechToText().AddServerSpeechToText("Transcribe")
                    .AddChat("Claude")
                    .AddServerTextToSpeech("ReadOpenAI");
            });
        });

        builder.UseSpineAI(o =>
        {
            o.Backend = new Uri(SampleServer, "ai");
            o.AuthorizationHeader = SignedInHeaderAsync;
            // The app's own functions, shared with UseSpineVoice: Apple Intelligence, the server's Assistant and Voice chat
            // can all call it. The server has it too (MauiSpineSampleApp.Shared), so a chat can run it on either side.
            o.Functions.Add(MauiSpineSampleApp.Shared.SampleFunctions.ShowTime);
            // The Generated images page reads postcards from the messaging sample's API, another service than the features.
            o.AssetsBackend = new Uri("http://localhost:5240/ai");
            o.Feature("Assistant", f => f
#if IOS || MACCATALYST
                // IsIOSVersionAtLeast is true on Mac Catalyst on macOS 26 as well.
                .OnDevice(_ => OperatingSystem.IsIOSVersionAtLeast(26)
                    ? new Microsoft.Maui.Essentials.AI.AppleIntelligenceChatClient()
                    : throw new PlatformNotSupportedException("Apple Intelligence needs iOS or macOS 26."))
#endif
                .ThenServer());
            o.Feature("ServerAssistant", f => f.Server("Assistant"));
            o.Feature("Claude", f => f.Server("Claude"));
            o.Feature("Story", f => f.Server());
        });

        // The Guards page's own guard: a confirmation before a page opens or a command runs.
        builder.Services.AddSpineGuard<MauiSpineSampleApp.Pages.Guards.ConfirmAttribute, MauiSpineSampleApp.Pages.Guards.ConfirmGuard>();

        // The reference app (Pages/Reference): its data, and the Showcase's switch between the slide and the fade.
        builder.Services.AddSingleton<MyApp.Services.NoteStore>();
        builder.Services.AddSingleton<ISpineTransitions, MauiSpineSampleApp.Pages.Reference.SwitchableTransitions>();

        builder.Services.AddSingleton<MauiSpineSampleApp.Push.PushLog>();
        builder.Services.AddSingleton<MauiSpineSampleApp.Push.PushServer>();
        builder.Services.AddSingleton<MauiSpineSampleApp.Widgets.PushWidgetContent>();
        builder.Services.AddSingleton(new MauiSpineSampleApp.Widgets.RemoteWidgetSource(new Uri(SampleServer, "widget/remote")));

        // The live-score demo's one game, shared by the Widgets and Live Activities pages and the widget.
        builder.Services.AddSingleton<MauiSpineSampleApp.Widgets.Hockey.LiveScore>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        // Spine.Voice's timings on stdout, which `devicectl device process launch --console` shows for a Release build on a phone.
        builder.Logging.AddProvider(new StdoutLoggerProvider("Plugin.Maui.Spine.Voice"));
        builder.Logging.AddFilter("Plugin.Maui.Spine.Voice", LogLevel.Debug);

        var app = builder.Build();

        // Subscribed as soon as the service exists: an activity that ended while the app was not running is
        // reported as the app launches, before any page could be listening.
        var log = app.Services.GetRequiredService<MauiSpineSampleApp.Push.PushLog>();
        app.Services.GetRequiredService<Plugin.Maui.Spine.Common.ILiveActivityService>().ActivityEnded +=
            activity => log.Note("live activity", $"{activity.Kind} ended outside the app");

        return app;
    }

    // A value the build put in the assembly (-p:SpineGoogleServerClientId=…, -p:SpineMicrosoftClientId=…).
    private static string BuildSetting(string key) =>
        typeof(MauiProgram).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == key)?.Value
        ?? throw new InvalidOperationException($"The build did not set {key}; pass -p:{key}=… (see the project file).");

    // The Showcase server: on this computer by default (a simulator, or Android through adb reverse), or the one in
    // Azure with -p:SpineSampleServer=https://… (a phone; samples/MauiSpineSampleApp.Server/README.md).
    private static readonly Uri SampleServer = new(BuildSetting("SpineSampleServer").TrimEnd('/') + "/");

    /// <summary>The signed-in user's <c>Authorization</c> header for the sample server, or none when signed out.</summary>
    private static Task<string?> SignedInHeaderAsync(CancellationToken cancellationToken) =>
        IPlatformApplication.Current?.Services.GetService<Plugin.Maui.Spine.Authentication.ISignedInSession>() is { } session
            ? session.GetAuthorizationHeaderAsync(cancellationToken)
            : Task.FromResult<string?>(null);
}

/// <summary>Writes one category's log lines to stdout.</summary>
internal sealed class StdoutLoggerProvider(string category) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => categoryName.StartsWith(category, StringComparison.Ordinal) ? new Logger() : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

    public void Dispose()
    {
    }

    private sealed class Logger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {logLevel}: {formatter(state, exception)}{(exception is null ? "" : $" {exception.GetType().Name}: {exception.Message}")}");
    }
}
