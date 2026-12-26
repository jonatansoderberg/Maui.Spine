using System.Collections.ObjectModel;
using System.Globalization;
using MauiSpineSampleApp.Pages.Avatars;
using MauiSpineSampleApp.Shared;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Plugin.Maui.Spine.AI;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Controls.Avatar;
using Plugin.Maui.Spine.Voice;

namespace MauiSpineSampleApp.Pages.Chat;

public partial class ChatPageViewModel : SampleViewModel
{
    private readonly IReadOnlyList<ObservableObject> _options;
    private readonly SpineVoiceOptions _voiceOptions;
    private readonly IHighlights _highlights;
    private IDispatcherTimer? _clock;
    private DateTime _callStarted;
    private IEdgeGlow? _edge;
    private CancellationTokenSource? _connecting;
    private string _using = "";
    private string _voiceFeature = "Voice";
    private const string CallKey = "chat.call";
    // In the order of the "Model for calls" choices.
    private static readonly string[] CallFeatures = ["Voice", "VoiceFull", "VoiceLive", "Claude", "ClaudeOpenAIVoice"];

    public ChatPageViewModel()
    {
        var services = IPlatformApplication.Current!.Services;

        // Typed turns go to the chosen model: the in-app demo, Spine.AI's Assistant (the device first, then the Showcase
        // server) or the server's alone. The server's Assistant has two functions: get_my_bookings runs there with the
        // signed-in user, and show_time runs on the phone or on the server, as this chat's options say.
        IChatClient demo = new DemoChatClient();
        var assistant = services.GetRequiredKeyedService<IChatClient>("Assistant");
        var server = services.GetRequiredKeyedService<IChatClient>("ServerAssistant");
        Client = demo;

        // Spoken turns go to one of the Showcase server's realtime features, or to Claude through a voice pipeline (the
        // phone or the server writes the user down and reads the answer), in the same conversation: the microphone
        // connects a session that is given the turns so far and adds its own to Messages.
        _voiceOptions = services.GetRequiredService<SpineVoiceOptions>();
        _highlights = services.GetRequiredService<IHighlights>();
        Server = _voiceOptions.SessionEndpoint?.ToString() ?? "http://localhost:5100/ai";
        Session = services.GetRequiredService<IVoiceSession>();
        Session.StateChanged += OnStateChanged;
        Session.Ended += OnEnded;
        Driver = new VoiceAvatarDriver(Session);
        // "Tack, hej då" ends the call, as with a person, and a typed conversation too (ChatView.EndsOnIntent).
        Session.EndsOnGoodbye = true;
        // A simulator has no echo cancellation: the Mac's speaker reaches its microphone, the model hears its own answer
        // as the user talking over it, and cuts it off. Not sending the microphone while it speaks avoids that.
        if (DeviceInfo.DeviceType == DeviceType.Virtual)
            Session.Duplex = VoiceDuplex.HalfWhileSpeaking;

        var model = new ChoiceGroup("Model for typed turns", [
            new Choice("Demo", "Canned answers in the app, with a tool-call card.", () => Use(demo, "Demo answers in the app")),
            new Choice("Assistant", "Spine.AI's Assistant: Apple Intelligence on the device when it has it, else the Showcase server.", () => Use(assistant, "Spine.AI's Assistant: the device first, then the server")),
            new Choice("Server", "The Showcase server's Assistant. Ask \"Vilka bokningar har jag?\" signed in and signed out, or \"Vad är klockan?\".", () => Use(server, "The server's Assistant: ask about your bookings or the time")),
        ]);
        model.Select(0);
        Use(demo, "Demo answers in the app");

        var voiceModel = new ChoiceGroup("Model for calls", [
            new Choice("Realtime 2.1 mini", "The server's Voice feature: gpt-realtime-2.1-mini, the app connects to OpenAI with a short-lived token.", () => Call("Voice")),
            new Choice("Realtime 2.1", "VoiceFull: gpt-realtime-2.1, the larger model, about four times the price.", () => Call("VoiceFull")),
            new Choice("GPT-Live", "VoiceLive: gpt-live-1, full duplex, through the server's relay; gpt-6-luna answers the bookings and the clock.", () => Call("VoiceLive")),
            new Choice("Claude", "A voice pipeline: the phone writes you down (the server when it cannot), the server's Claude answers, and the phone's voice reads it.", () => Call("Claude")),
            new Choice("Claude, OpenAI's voice", "The same pipeline, read aloud by the server's OpenAI voice (ReadOpenAI), streamed as it is made.", () => Call("ClaudeOpenAIVoice")),
        ]);
        // The model for calls is remembered, so a new build or a restart calls the same one.
        _voiceFeature = Preferences.Default.Get(CallKey, "Voice");
        voiceModel.Select(Math.Max(0, Array.IndexOf(CallFeatures, _voiceFeature)));

        var limit = new ChoiceGroup("Time limit per call", [
            new Choice("The server's", "The feature's MaxMinutes (3 minutes in the sample).", () => Session.MaxMinutes = null),
            new Choice("1 minute", "IVoiceSession.MaxMinutes = 1: the server reserves and allows one minute.", () => Session.MaxMinutes = 1),
            new Choice("30 seconds", "IVoiceSession.MaxMinutes = 0.5.", () => Session.MaxMinutes = 0.5),
        ]);
        limit.Select(0);

        var avatars = new ChoiceGroup("Avatar", [
            .. VoiceAvatars.All.Select(a => new Choice(a.Name, a.Name switch
            {
                "Bars" or "Ring" => "Built into Spine: the answer's sound one way, the microphone's the other.",
                _ when a.Preset is not null => "A figure of the Mini package: its eyes follow the conversation, and they move as it speaks.",
                _ => "A character or ambient avatar following the conversation: its state, the levels and the mouth.",
            }, () => Avatar = a)),
            new Choice("None", "No avatar above the chat.", () => Avatar = null),
        ]);
        avatars.Select(VoiceAvatars.All.ToList().FindIndex(a => a.Name == DefaultAvatar));

        _options = [
            model,
            voiceModel,
            limit,
            new ToggleOption("Read the clock on the server", "show_time is on both sides; this chat runs it on the server instead of the phone (ChatOptions.Prefer for typed turns, IVoiceSession.Prefer for spoken ones).", () => ClockOnServer, value => ClockOnServer = value),
            new ToggleOption("Show function calls", "A card for each function the model called (ChatView.ShowToolCalls), for debugging; the model tells the user the result anyway.", () => ShowToolCalls, value => ShowToolCalls = value),
            avatars,
            new ToggleOption("End on goodbye", "Say or type goodbye (\"tack, hej då\") and the conversation ends once the answer has been said: a call hangs up (IVoiceSession.EndsOnGoodbye), a typed chat shows \"Conversation ended\" and the next message starts anew (ChatView.EndsOnIntent). Every model, Claude's included: end_conversation is built into Spine.", () => EndsOnIntent, value => EndsOnIntent = value),
            new ToggleOption("Glow the screen's edge", "During a call the window's edge glows with the answer's level (Spine.Controls.Highlight).", () => Edge, value => Edge = value),
            new TextOption("Server", "The Showcase server's AI prefix for calls; on a phone, the Mac's address on the network or the Azure one.", () => Server, value => Server = value, Microsoft.Maui.Keyboard.Url),
        ];

        // The header bar has one trailing slot; the chat's menu takes it from the base class's theme menu.
        PageActions.Remove(PageActions.Single(a => a.Menu == ThemeMenu));
        PageActions.Add(new PageAction(null, new MenuItems
        {
            new MenuAction("Options", null, ShowChatOptionsCommand),
            new MenuAction("New chat", null, NewChatCommand),
        }) { Icon = "more.svg", Description = "Chat" });
    }

    /// <summary>The conversation, typed and spoken; the view adds the typed turns, the voice session the spoken ones.</summary>
    public ObservableCollection<ChatMessage> Messages { get; } = [];

    public IReadOnlyList<string> Suggestions { get; } = ["Vilka bokningar har jag?", "Vad är klockan?", "Summarise my race"];

    [ObservableProperty]
    public partial IChatClient Client { get; set; }

    /// <summary>Whether goodbye ends the conversation: the call's EndsOnGoodbye and the typed chat's EndsOnIntent.</summary>
    [ObservableProperty]
    public partial bool EndsOnIntent { get; set; } = true;

    partial void OnEndsOnIntentChanged(bool value) => Session.EndsOnGoodbye = value;

    /// <summary>What the line above the chat says: the model for typed turns, or the call's state.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = "";

    /// <summary>The chat's options: where show_time runs.</summary>
    [ObservableProperty]
    public partial ChatOptions Options { get; set; } = new ChatOptions().Prefer(SampleFunctions.ShowTime.Name, SpineAIFunctionSide.Device);

    [ObservableProperty]
    public partial bool ClockOnServer { get; set; }

    partial void OnClockOnServerChanged(bool value)
    {
        var side = value ? SpineAIFunctionSide.Server : SpineAIFunctionSide.Device;
        Options = new ChatOptions().Prefer(SampleFunctions.ShowTime.Name, side);
        Session.Prefer(SampleFunctions.ShowTime.Name, side);
    }

    [ObservableProperty]
    public partial bool ShowToolCalls { get; set; } = true;

    /// <summary>The spoken half of the conversation.</summary>
    public IVoiceSession Session { get; }

    /// <summary>The avatar follows the call: its state, the levels and bands each way, the mouth on the answer.</summary>
    public AvatarDriver Driver { get; }

    /// <summary>The avatar above the chat, idle until a call starts; null shows none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsAvatar))]
    public partial AvatarChoice? Avatar { get; set; } = VoiceAvatars.All.First(a => a.Name == DefaultAvatar);

    private const string DefaultAvatar = "Mini Blue";

    public bool ShowsAvatar => Avatar is not null;

    /// <summary>A call is on or connecting: the microphone is a hang-up button, typed text goes into the call, the avatar shows.</summary>
    [ObservableProperty]
    public partial bool IsTalking { get; set; }

    /// <summary>The Showcase server's AI prefix for calls; on a phone, the Mac's address on the network.</summary>
    [ObservableProperty]
    public partial string Server { get; set; }

    [ObservableProperty]
    public partial bool Edge { get; set; }

    partial void OnEdgeChanged(bool value) => UpdateEdge();

    partial void OnIsTalkingChanged(bool value) => UpdateEdge();

    private void UpdateEdge()
    {
        _edge?.Dispose();
        _edge = null;
        if (Edge && IsTalking && Application.Current?.Windows.FirstOrDefault() is { } window)
        {
            _edge = _highlights.AttachEdge(window);
            _edge.Intensity = () => Session.UpdateFrame().OutputLevel;
        }
    }

    private void Call(string feature)
    {
        _voiceFeature = feature;
        Preferences.Default.Set(CallKey, feature);
    }

    private void Use(IChatClient client, string label)
    {
        Client = client;
        _using = label;
        if (!IsTalking)
            Status = label;
    }

    /// <summary>
    /// The microphone: starts a call in this conversation, ends the one that is on, or gives up on one still connecting.
    /// Never busy, so the hang-up button works while the call connects.
    /// </summary>
    [RelayCommand]
    private void Talk()
    {
        if (_connecting is { } connecting)
            connecting.Cancel();
        else if (IsTalking)
            _ = HangUpAsync();
        else
            _ = CallAsync();
    }

    private async Task CallAsync()
    {
        if (!Uri.TryCreate(Server, UriKind.Absolute, out var endpoint))
        {
            Status = "The server address is not a URL.";
            return;
        }

        _voiceOptions.SessionEndpoint = endpoint;
        IsTalking = true;
        Status = "Connecting…";
        using var connecting = _connecting = new CancellationTokenSource();
        _ = SayWakingAsync(connecting);
        try
        {
            await Session.ConnectAsync(_voiceFeature, Messages, connecting.Token);
            IsConnected = true;
            _callStarted = DateTime.UtcNow;
            _clock ??= Application.Current!.Dispatcher.CreateTimer();
            _clock.Interval = TimeSpan.FromSeconds(1);
            _clock.Tick -= OnClock;
            _clock.Tick += OnClock;
            _clock.Start();
            ShowStatus();
        }
        catch (OperationCanceledException) when (connecting.IsCancellationRequested)
        {
            IsTalking = false;
            Status = _using;
        }
        catch (Exception e)
        {
            IsTalking = false;
            Status = e switch
            {
                AIFeatureOffException { Reason: AIOffReason.SignInRequired } off => $"The server's {off.Feature} feature answers signed-in users only; sign in first.",
                AIFeatureOffException { Reason: AIOffReason.Budget } off => $"Today's {off.Feature} budget is spent; try again tomorrow.",
                AIFeatureOffException off => $"The server's {off.Feature} feature is off ({off.Reason}). Does it have the provider's key?",
                AIRateLimitedException limited => $"Too many calls; try again in {limited.RetryAfter?.TotalSeconds:0} s.",
                _ => e.Message,
            };
        }
        finally
        {
            _connecting = null;
        }
    }

    // The sample server in Azure sleeps when idle (the free plan) and takes up to a minute to start; Spine.Voice keeps
    // asking meanwhile, and the line says why the call is slow to connect.
    private async Task SayWakingAsync(CancellationTokenSource connecting)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(4), connecting.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (_connecting == connecting && !IsConnected)
            Status = "Waking the server… after a pause the first call takes up to a minute.";
    }

    private async Task HangUpAsync()
    {
        _clock?.Stop();
        await Session.EndAsync();
        IsTalking = IsConnected = false;
        Status = _using;
    }

    /// <summary>Text typed during a call: said into the call, and answered aloud. Only once it is connected, so the composer keeps it until then.</summary>
    [RelayCommand(CanExecute = nameof(IsConnected))]
    private Task Say(string text) => Session.SendTextAsync(text);

    /// <summary>The call is connected: typed text can go into it.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SayCommand))]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial bool Muted { get; set; }

    partial void OnMutedChanged(bool value)
    {
        Session.IsMuted = value;
        OnPropertyChanged(nameof(MuteText));
    }

    public string MuteText => Muted ? "Unmute" : "Mute";

    [RelayCommand]
    private void ToggleMute() => Muted = !Muted;

    /// <summary>Cuts the answer off, as talking over it would.</summary>
    [RelayCommand]
    private void Interrupt() => Session.Interrupt();

    [RelayCommand]
    private Task ShowChatOptions() => ShowOptionsAsync("Chat", _options);

    [RelayCommand]
    private async Task NewChat()
    {
        _connecting?.Cancel();
        if (IsTalking)
            await HangUpAsync();
        Messages.Clear();
    }

    private void OnStateChanged(VoiceState state) => ShowStatus();

    private void OnEnded(VoiceSessionEnd reason, Exception? error)
    {
        IsTalking = IsConnected = false;
        _clock?.Stop();
        Status = error is not null ? $"The call ended: {error.Message}"
            : reason switch
            {
                VoiceSessionEnd.Goodbye => "You said goodbye, so it hung up.",
                VoiceSessionEnd.TimeLimit => string.Create(CultureInfo.InvariantCulture, $"Time's up: the call ended at its limit, after {DateTime.UtcNow - _callStarted:m\\:ss}."),
                VoiceSessionEnd.Provider => "The provider ended the call.",
                _ => _using,
            };
    }

    public override async Task OnDisappearingAsync(NavigationDirection navigationDirection)
    {
        _connecting?.Cancel();
        Edge = false;
        await HangUpAsync();

        // The app's services keep every session they have made (it is IAsyncDisposable) until the app ends, and the
        // session its listeners: without this a closed page would stay in memory with it.
        if (navigationDirection == NavigationDirection.Back)
        {
            Session.StateChanged -= OnStateChanged;
            Session.Ended -= OnEnded;
        }
    }

    private void OnClock(object? sender, EventArgs e) => ShowStatus();

    private void ShowStatus()
    {
        if (!Session.IsConnected)
            return;
        // How long the call has lasted, and what is left of its limit when it has one.
        var lasted = string.Create(CultureInfo.InvariantCulture, $" · {DateTime.UtcNow - _callStarted:m\\:ss}");
        var left = Session.TimeLeft is { } t ? string.Create(CultureInfo.InvariantCulture, $", {t:m\\:ss} left") : "";
        var voice = Session.SpokenVoice is { } v ? $" · {v}" : "";
        Status = $"Call: {Session.State}{voice}{lasted}{left}";
    }
}
