using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Plugin.Maui.Spine.AI;

namespace Plugin.Maui.Spine.Voice.Tests;

/// <summary>A provider's socket that the test speaks for: events go in with <see cref="Push"/>, and what the app sent is kept.</summary>
internal sealed class ScriptedSocket : IVoiceSocket
{
    private readonly Channel<string?> _incoming = Channel.CreateUnbounded<string?>();
    private int _pushed;
    private int _receives;

    public Uri? Url { get; private set; }
    public IReadOnlyDictionary<string, string> Headers { get; private set; } = new Dictionary<string, string>();
    public string? Bearer => Headers.TryGetValue("Authorization", out var header) && header.StartsWith("Bearer ", StringComparison.Ordinal) ? header[7..] : null;
    public ConcurrentQueue<JsonElement> Sent { get; } = new();
    public bool Closed { get; private set; }
    public string? CloseReason => "1000: done";

    public IEnumerable<JsonElement> OfType(string type) => Sent.Where(m => m.GetProperty("type").GetString() == type);

    public void Push(object message)
    {
        Interlocked.Increment(ref _pushed);
        _incoming.Writer.TryWrite(JsonSerializer.Serialize(message));
    }

    /// <summary>
    /// Waits until the session has handled every event pushed so far. Its loop asks for the next event only
    /// when it is done with the one before, so one more receive than pushes means none is left: a test that
    /// moves the clock or ends the session after a push waits for this, not for a number of milliseconds.
    /// </summary>
    public async Task Handled()
    {
        for (var i = 0; i < 1000 && Volatile.Read(ref _receives) <= Volatile.Read(ref _pushed); i++)
            await Task.Delay(10);
        Assert.True(Volatile.Read(ref _receives) > Volatile.Read(ref _pushed), "the session did not handle what was pushed");
    }

    public void Hangup() => _incoming.Writer.TryWrite(null);

    public Task ConnectAsync(Uri url, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        Url = url;
        Headers = headers;
        return Task.CompletedTask;
    }

    public Task SendAsync(string message, CancellationToken cancellationToken)
    {
        Sent.Enqueue(JsonDocument.Parse(message).RootElement.Clone());
        return Task.CompletedTask;
    }

    public async Task<string?> ReceiveAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _receives);
        return await _incoming.Reader.ReadAsync(cancellationToken);
    }

    public Task CloseAsync(CancellationToken cancellationToken)
    {
        Closed = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>The backend's token endpoint.</summary>
internal sealed class TokenHandler : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public string Body { get; set; } = """
        { "feature": "Voice", "protocol": "openai", "model": "gpt-realtime", "url": "wss://api.openai.com/v1/realtime?model=gpt-realtime",
          "token": "ek_test", "expiresAt": "2026-10-15T10:01:00+00:00", "maxMinutes": 3 }
        """;
    public TimeSpan? RetryAfter { get; set; }
    public HttpRequestMessage? Last { get; private set; }

    /// <summary>Token requests that fail to connect first, as to a server that is still starting.</summary>
    public int Unreachable { get; set; }
    public int Requests { get; private set; }

    /// <summary>What <c>POST …/functions/{feature}/{name}</c> answers, and the bodies it was sent.</summary>
    public (HttpStatusCode Status, string Body) Function { get; set; } = (HttpStatusCode.OK, """{ "result": "from the server" }""");
    public ConcurrentQueue<(HttpRequestMessage Request, string Body)> FunctionCalls { get; } = new();

    /// <summary>The bodies <c>POST …/realtime/{feature}/usage</c> was sent.</summary>
    public ConcurrentQueue<(HttpRequestMessage Request, string Body)> UsageReports { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri!.AbsolutePath.EndsWith("/usage", StringComparison.Ordinal))
        {
            UsageReports.Enqueue((request, await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{ "settled": true }""", Encoding.UTF8, "application/json") };
        }
        if (request.RequestUri!.AbsolutePath.Contains("/functions/", StringComparison.Ordinal))
        {
            FunctionCalls.Enqueue((request, await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(Function.Status) { Content = new StringContent(Function.Body, Encoding.UTF8, "application/json") };
        }

        Last = request;
        if (++Requests <= Unreachable)
            throw new HttpRequestException("Could not connect to the server.");
        var response = new HttpResponseMessage(Status) { Content = new StringContent(Body, Encoding.UTF8, "application/json") };
        if (RetryAfter is { } wait)
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(wait);
        return response;
    }
}

public sealed class SessionTests : IAsyncLifetime
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 10, 15, 10, 0, 0, TimeSpan.Zero));
    private readonly ScriptedSocket _socket = new();
    private readonly TokenHandler _tokens = new();
    private readonly SpineVoiceOptions _options = new();
    private FakePlatform _audio = null!;
    private VoiceSession _session = null!;
    private readonly List<(VoiceSessionEnd Reason, Exception? Error)> _ended = [];

    public Task InitializeAsync()
    {
        _options.SessionEndpoint = new Uri("https://api.example.com/ai/");
        _options.AuthorizationHeader = _ => Task.FromResult<string?>("Bearer app-token");
        _options.HttpHandler = _tokens;
        _audio = new FakePlatform(_time);
        _session = new VoiceSession(_audio, _options, new VoiceTokenClient(_options, _ => Task.FromResult<string?>("phone-1")),
            () => _socket, action => action(), _time);
        _session.Ended += (reason, error) => _ended.Add((reason, error));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _session.DisposeAsync();

    private async Task ConnectAsync()
    {
        await _session.ConnectAsync("Voice");
        _time.Advance(TimeSpan.FromSeconds(1));    // past the echo canceller's convergence
    }

    /// <summary>Waits for the receive loop to handle what was pushed.</summary>
    private static async Task Until(Func<bool> condition, string what)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition(), what);
    }

    private static string Audio(int samples, short value = 1000)
    {
        var bytes = new byte[samples * 2];
        for (var i = 0; i < samples; i++)
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), value);
        return Convert.ToBase64String(bytes);
    }

    [Fact]
    public async Task Connecting_asks_the_backend_for_a_token_and_opens_the_providers_socket_with_it()
    {
        await ConnectAsync();

        Assert.Equal("https://api.example.com/ai/realtime/Voice", _tokens.Last?.RequestUri?.ToString());
        Assert.Equal(HttpMethod.Post, _tokens.Last?.Method);
        Assert.Equal("Bearer app-token", _tokens.Last?.Headers.Authorization?.ToString());
        Assert.Equal("phone-1", _tokens.Last?.Headers.GetValues("Spine-Installation").Single());
        // The user's time zone and the call's conversation, for the server's functions.
        Assert.False(string.IsNullOrEmpty(_tokens.Last?.Headers.GetValues("Spine-Time-Zone").Single()));
        Assert.Matches("^[0-9a-f]{32}$", _tokens.Last?.Headers.GetValues("Spine-Conversation").Single());
        Assert.Equal("wss://api.openai.com/v1/realtime?model=gpt-realtime", _socket.Url?.ToString());
        Assert.Equal("ek_test", _socket.Bearer);
        Assert.True(_audio.IsRunning);
        Assert.True(_session.IsConnected);
        Assert.Equal(TimeSpan.FromMinutes(3) - TimeSpan.FromSeconds(1), _session.TimeLeft);
        Assert.Equal(VoiceState.Listening, _session.UpdateFrame().State);
    }

    [Fact]
    public async Task A_server_that_is_still_starting_is_asked_again_until_it_answers()
    {
        _tokens.Unreachable = 2;
        var client = new VoiceTokenClient(_options, _ => Task.FromResult<string?>("phone-1")) { RetryDelay = TimeSpan.FromMilliseconds(10) };

        var token = await client.RequestAsync("Voice", CancellationToken.None);

        Assert.Equal("ek_test", token.Token);
        Assert.Equal(3, _tokens.Requests);
    }

    [Fact]
    public async Task A_server_that_never_starts_fails_with_its_error_once_the_wait_is_over()
    {
        _tokens.Unreachable = int.MaxValue;
        var client = new VoiceTokenClient(_options, _ => Task.FromResult<string?>("phone-1"))
        {
            RetryDelay = TimeSpan.FromMilliseconds(10),
            WakeTimeout = TimeSpan.FromMilliseconds(100),
        };

        var failed = await Assert.ThrowsAsync<HttpRequestException>(() => client.RequestAsync("Voice", CancellationToken.None));

        Assert.Equal("Could not connect to the server.", failed.Message);
        Assert.True(_tokens.Requests > 1);
    }

    [Fact]
    public async Task A_feature_that_needs_sign_in_is_off_and_nothing_is_left_open()
    {
        _tokens.Status = HttpStatusCode.Forbidden;
        _tokens.Body = """{ "off": "signInRequired" }""";

        var e = await Assert.ThrowsAsync<AIFeatureOffException>(() => _session.ConnectAsync("Voice"));

        Assert.Equal(AIOffReason.SignInRequired, e.Reason);
        Assert.False(_audio.IsRunning);
        Assert.Equal(VoiceState.Idle, _session.State);
    }

    [Fact]
    public async Task Too_many_sessions_say_when_to_try_again()
    {
        _tokens.Status = HttpStatusCode.TooManyRequests;
        _tokens.Body = "{}";
        _tokens.RetryAfter = TimeSpan.FromSeconds(20);

        var e = await Assert.ThrowsAsync<AIRateLimitedException>(() => _session.ConnectAsync("Voice"));

        Assert.Equal(TimeSpan.FromSeconds(20), e.RetryAfter);
    }

    [Fact]
    public async Task A_protocol_Spine_cannot_speak_is_refused_before_the_microphone_opens()
    {
        _tokens.Body = _tokens.Body.Replace("\"openai\"", "\"gemini\"");

        var e = await Assert.ThrowsAsync<NotSupportedException>(() => _session.ConnectAsync("Voice"));

        Assert.Contains("gemini", e.Message);
        Assert.False(_audio.IsRunning);
        Assert.Null(_socket.Url);
    }

    [Fact]
    public async Task The_microphone_goes_out_in_frames_of_about_100_ms()
    {
        await ConnectAsync();

        _audio.Capture(Signals.Sine(440, 48_000, 48_000, 0.3f), 48_000);    // one second at the device's rate

        await Until(() => _socket.OfType("input_audio_buffer.append").Count() >= 9, "nine or ten frames of audio");
        var frame = Convert.FromBase64String(_socket.OfType("input_audio_buffer.append").First().GetProperty("audio").GetString()!);
        Assert.InRange(frame.Length, 4800, 4800 + 2048);
    }

    [Fact]
    public async Task Client_tools_are_added_to_the_session_when_it_connects()
    {
        _tokens.Body = TokenWithShowTime;
        _options.Functions.Add(AIFunctionFactory.Create(() => "12:00", "show_time", "Says what time it is."));

        await ConnectAsync();

        await Until(() => _socket.OfType("session.update").Any(), "a session.update");
        var tool = _socket.OfType("session.update").Single().GetProperty("session").GetProperty("tools")[0];
        Assert.Equal("show_time", tool.GetProperty("name").GetString());
        Assert.Equal("function", tool.GetProperty("type").GetString());
        Assert.Equal("object", tool.GetProperty("parameters").GetProperty("type").GetString());
    }

    [Fact]
    public async Task The_answer_plays_per_item_and_the_states_follow_it()
    {
        await ConnectAsync();
        var states = new List<VoiceState>();
        _session.StateChanged += states.Add;

        _socket.Push(new { type = "response.created", response = new { id = "r1" } });
        await Until(() => _session.State == VoiceState.Thinking, "thinking");
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a1", delta = Audio(2400) });
        _socket.Push(new { type = "response.output_audio.done", item_id = "a1" });
        _socket.Push(new { type = "response.done", response = new { id = "r1", status = "completed" } });
        await Until(() => _audio.IsPlaying, "the answer queued");
        Assert.Equal(VoiceState.Speaking, _session.UpdateFrame().State);

        await _socket.Handled();
        _audio.Render(4800, 48_000);                  // 100 ms at the device's rate: all of it
        Assert.Equal(VoiceState.Listening, _session.UpdateFrame().State);
        Assert.Equal([VoiceState.Thinking, VoiceState.Speaking, VoiceState.Listening], states);
    }

    private sealed class VisemeScript : IVisemeSource
    {
        public List<PlaybackPosition> Asked { get; } = [];

        public int VisemeAt(PlaybackPosition playing)
        {
            Asked.Add(playing);
            return playing.Played < TimeSpan.FromMilliseconds(30) ? Visemes.P : Visemes.Aa;
        }
    }

    [Fact]
    public async Task The_frame_carries_the_viseme_the_source_gives_for_what_is_playing()
    {
        var visemes = new VisemeScript();
        _options.VisemeSource = visemes;
        await ConnectAsync();
        Assert.Equal(Visemes.None, _session.UpdateFrame().Viseme);    // nothing playing: the source is not asked

        _socket.Push(new { type = "response.created", response = new { id = "r1" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a1", delta = Audio(2400) });
        await Until(() => _audio.IsPlaying, "the answer queued");
        _audio.Render(960, 48_000);                   // 20 ms
        Assert.Equal(Visemes.P, _session.UpdateFrame().Viseme);
        _audio.Render(1920, 48_000);                  // 60 ms
        Assert.Equal(Visemes.Aa, _session.UpdateFrame().Viseme);

        Assert.Equal("a1", visemes.Asked[^1].ItemId);
        Assert.Equal(60, visemes.Asked[^1].Played.TotalMilliseconds, 0.5);    // the resampler's filter lags a sample
        Assert.Equal(2, visemes.Asked.Count);
    }

    [Fact]
    public async Task Talking_over_the_answer_cuts_it_off_and_tells_the_model_how_much_was_heard()
    {
        await ConnectAsync();
        _socket.Push(new { type = "response.created", response = new { id = "r1" } });
        _socket.Push(new { type = "response.output_audio_transcript.delta", item_id = "a1", delta = "Det var en gång" });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a1", delta = Audio(24_000) });
        await Until(() => _audio.IsPlaying, "the answer queued");
        _audio.Render(9600, 48_000);                  // 200 ms played

        _socket.Push(new { type = "input_audio_buffer.speech_started", audio_start_ms = 1200, item_id = "u2" });

        await Until(() => _socket.OfType("conversation.item.truncate").Any(), "a truncate");
        var truncate = _socket.OfType("conversation.item.truncate").Single();
        Assert.Equal("a1", truncate.GetProperty("item_id").GetString());
        Assert.InRange(truncate.GetProperty("audio_end_ms").GetInt32(), 199, 201);
        Assert.Single(_socket.OfType("response.cancel"));
        Assert.False(_audio.IsPlaying);
        Assert.Equal(VoiceState.Interrupted, _session.UpdateFrame().State);
        Assert.Equal(true, _session.Transcript.Single().AdditionalProperties?[VoiceSession.InterruptedKey]);

        _time.Advance(TimeSpan.FromMilliseconds(700));
        Assert.Equal(VoiceState.Listening, _session.UpdateFrame().State);
    }

    [Fact]
    public async Task Speech_while_nothing_plays_is_not_an_interruption()
    {
        await ConnectAsync();

        _socket.Push(new { type = "input_audio_buffer.speech_started", audio_start_ms = 100, item_id = "u1" });
        _socket.Push(new { type = "input_audio_buffer.speech_stopped", audio_end_ms = 900, item_id = "u1" });
        await Task.Delay(50);

        Assert.Empty(_socket.OfType("conversation.item.truncate"));
        Assert.Empty(_socket.OfType("response.cancel"));
    }

    [Fact]
    public async Task The_transcript_has_both_sides_in_the_order_they_were_said()
    {
        await ConnectAsync();

        _socket.Push(new { type = "input_audio_buffer.committed", item_id = "u1", previous_item_id = (string?)null });
        _socket.Push(new { type = "response.created", response = new { id = "r1" } });
        _socket.Push(new { type = "response.output_audio_transcript.delta", item_id = "a1", delta = "Hej" });
        _socket.Push(new { type = "response.output_audio_transcript.delta", item_id = "a1", delta = " Jonatan!" });
        _socket.Push(new { type = "conversation.item.input_audio_transcription.completed", item_id = "u1", transcript = "Hej där. " });
        _socket.Push(new { type = "response.output_audio_transcript.done", item_id = "a1", transcript = "Hej Jonatan!" });

        await Until(() => _session.Transcript.Count == 2 && _session.Transcript[0].Text == "Hej där.", "both turns");
        Assert.Equal(ChatRole.User, _session.Transcript[0].Role);
        Assert.Equal(ChatRole.Assistant, _session.Transcript[1].Role);
        Assert.Equal("Hej Jonatan!", _session.Transcript[1].Text);
    }

    [Fact]
    public async Task A_turn_that_could_not_be_transcribed_leaves_no_empty_line()
    {
        await ConnectAsync();

        _socket.Push(new { type = "input_audio_buffer.committed", item_id = "u1" });
        _socket.Push(new { type = "conversation.item.input_audio_transcription.failed", item_id = "u1", error = new { message = "x" } });

        await Until(() => _session.Transcript.Count == 0 && _socket.Sent.Count >= 0, "no line");
        await Task.Delay(50);
        Assert.Empty(_session.Transcript);
    }

    [Fact]
    public async Task A_client_tool_runs_and_its_answer_goes_back_to_the_model()
    {
        _tokens.Body = TokenWithShowTime;
        _options.Functions.Add(AIFunctionFactory.Create((string city) => $"12:00 i {city}", "show_time", "Says what time it is."));
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = "show_time", arguments = """{"city":"Visby"}""" });

        await Until(() => _socket.OfType("response.create").Any(), "a new response");
        var output = _socket.OfType("conversation.item.create").Single().GetProperty("item");
        Assert.Equal("function_call_output", output.GetProperty("type").GetString());
        Assert.Equal("c1", output.GetProperty("call_id").GetString());
        Assert.Contains("12:00 i Visby", output.GetProperty("output").GetString());
        Assert.Contains(_session.Transcript, m => m.Contents.OfType<FunctionCallContent>().Any(c => c.Name == "show_time"));
        Assert.Contains(_session.Transcript, m => m.Contents.OfType<FunctionResultContent>().Any(r => r.CallId == "c1"));
    }

    /// <summary>A token whose feature lists one device function, <c>show_time</c>.</summary>
    private const string TokenWithShowTime = """
        { "feature": "Voice", "protocol": "openai", "model": "gpt-realtime", "url": "wss://api.openai.com/v1/realtime?model=gpt-realtime",
          "token": "ek_test", "expiresAt": "2026-10-15T10:01:00+00:00", "maxMinutes": 3,
          "tools": [ { "name": "show_time", "description": "The time.", "parameters": { "type": "object", "properties": {} }, "runsOn": ["device"], "prefer": "device" } ] }
        """;

    private const string TokenWithFunctions = """
        { "feature": "Voice", "protocol": "openai", "model": "gpt-realtime", "url": "wss://api.openai.com/v1/realtime?model=gpt-realtime",
          "token": "ek_test", "expiresAt": "2026-10-15T10:01:00+00:00", "maxMinutes": 3,
          "tools": [
            { "name": "get_my_bookings", "description": "Lists the bookings.", "parameters": { "type": "object", "properties": { "days": { "type": "integer" } } }, "runsOn": ["server"], "prefer": "server" },
            { "name": "show_time", "description": "The time.", "parameters": { "type": "object", "properties": {} }, "runsOn": ["server", "device"], "prefer": "device" },
            { "name": "device_only", "description": "A device function the app lacks.", "parameters": { "type": "object", "properties": {} }, "runsOn": ["device"], "prefer": "device" }
          ] }
        """;

    private async Task<JsonElement> CallAsync(string callId, string name, string arguments = "{}")
    {
        _socket.Push(new { type = "response.function_call_arguments.done", call_id = callId, name, arguments });
        await Until(() => _socket.OfType("conversation.item.create").Any(m => m.GetProperty("item").GetProperty("call_id").GetString() == callId), $"the answer to {callId}");
        return _socket.OfType("conversation.item.create").Single(m => m.GetProperty("item").GetProperty("call_id").GetString() == callId).GetProperty("item");
    }

    [Fact]
    public async Task A_session_in_a_conversation_gives_the_model_its_turns_and_adds_to_it()
    {
        var conversation = new System.Collections.ObjectModel.ObservableCollection<ChatMessage>
        {
            new(ChatRole.User, "Jag heter Anna."),
            new(ChatRole.Assistant, "Hej Anna!"),
            new(ChatRole.Assistant, [new FunctionCallContent("c0", "show_time")]),
            new(ChatRole.Tool, [new FunctionResultContent("c0", "12:00")]),
            new(ChatRole.User, "") { AdditionalProperties = new() { [VoiceSession.PendingKey] = true } },
        };

        await _session.ConnectAsync("Voice", conversation);
        _time.Advance(TimeSpan.FromSeconds(1));

        await Until(() => _socket.OfType("conversation.item.create").Count() == 2, "the two text turns");
        var items = _socket.OfType("conversation.item.create").Select(m => m.GetProperty("item")).ToList();
        Assert.Equal(("user", "input_text", "Jag heter Anna."), (items[0].GetProperty("role").GetString(), items[0].GetProperty("content")[0].GetProperty("type").GetString(), items[0].GetProperty("content")[0].GetProperty("text").GetString()));
        Assert.Equal(("assistant", "output_text", "Hej Anna!"), (items[1].GetProperty("role").GetString(), items[1].GetProperty("content")[0].GetProperty("type").GetString(), items[1].GetProperty("content")[0].GetProperty("text").GetString()));
        Assert.Same(conversation, _session.Transcript);

        _socket.Push(new { type = "input_audio_buffer.committed", item_id = "u1" });
        await Until(() => conversation.Count == 6, "the spoken turn added to the conversation");

        // Hung up before the words came: the pending turn goes, and the conversation is the app's alone again.
        await _session.EndAsync();
        Assert.Equal(5, conversation.Count);
        Assert.NotSame(conversation, _session.Transcript);
    }

    [Fact]
    public async Task A_plain_connect_starts_its_own_empty_transcript_again()
    {
        var conversation = new List<ChatMessage> { new(ChatRole.User, "Hej") };
        await _session.ConnectAsync("Voice", conversation);
        await _session.EndAsync();

        await _session.ConnectAsync("Voice");

        Assert.NotSame(conversation, _session.Transcript);
        Assert.Empty(_session.Transcript);
        Assert.Single(conversation);
    }

    [Fact]
    public async Task The_users_turn_is_pending_until_its_words_arrive()
    {
        await ConnectAsync();

        _socket.Push(new { type = "input_audio_buffer.committed", item_id = "u1" });
        await Until(() => _session.Transcript.Count == 1, "the turn added");
        var pending = _session.Transcript.Single();
        Assert.Equal(ChatRole.User, pending.Role);
        Assert.Equal("", pending.Text);
        Assert.Equal(true, pending.AdditionalProperties?[VoiceSession.PendingKey]);

        _socket.Push(new { type = "conversation.item.input_audio_transcription.completed", item_id = "u1", transcript = " Vad är klockan? " });
        await Until(() => _session.Transcript.Single().Text.Length > 0, "the words");
        Assert.Equal("Vad är klockan?", _session.Transcript.Single().Text);
        Assert.False(_session.Transcript.Single().AdditionalProperties?.ContainsKey(VoiceSession.PendingKey) ?? false);
    }

    [Fact]
    public async Task The_features_catalogue_decides_and_an_app_function_it_does_not_list_is_not_offered()
    {
        _tokens.Body = TokenWithFunctions;
        _options.Functions.Add("show_time", "Says the time on the phone.", () => "12:00");
        _options.Functions.Add("open_page", "Opens a page.", () => "opened");

        await ConnectAsync();

        await Until(() => _socket.OfType("session.update").Any(), "a session.update");
        var tools = _socket.OfType("session.update").Single().GetProperty("session").GetProperty("tools").EnumerateArray().ToList();
        Assert.Equal(["get_my_bookings", "show_time"], tools.Select(t => t.GetProperty("name").GetString()));
        Assert.True(tools[0].GetProperty("parameters").GetProperty("properties").TryGetProperty("days", out _));
        Assert.Equal("Says the time on the phone.", tools[1].GetProperty("description").GetString());
    }

    [Fact]
    public async Task A_server_function_is_forwarded_with_the_apps_sign_in_and_its_result_goes_to_the_model()
    {
        _tokens.Body = TokenWithFunctions;
        _tokens.Function = (HttpStatusCode.OK, """{ "result": { "bookings": 2 } }""");
        await ConnectAsync();

        var output = await CallAsync("c1", "get_my_bookings", """{"days":3}""");

        var (request, body) = Assert.Single(_tokens.FunctionCalls);
        Assert.Equal("https://api.example.com/ai/functions/Voice/get_my_bookings", request.RequestUri?.ToString());
        Assert.Equal("Bearer app-token", request.Headers.Authorization?.ToString());
        Assert.Equal(3, JsonDocument.Parse(body).RootElement.GetProperty("arguments").GetProperty("days").GetInt32());
        Assert.Equal("c1", JsonDocument.Parse(body).RootElement.GetProperty("callId").GetString());
        Assert.Contains("\"bookings\":2", output.GetProperty("output").GetString());
    }

    [Fact]
    public async Task Arguments_that_are_not_JSON_reach_the_model_as_an_error_and_the_function_never_runs()
    {
        _tokens.Body = TokenWithShowTime;
        var ran = false;
        _options.Functions.Add(AIFunctionFactory.Create((string city) => { ran = true; return city; }, "show_time", "Says what time it is."));
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = "show_time", arguments = """{"city":"Vis""" });

        await Until(() => _socket.OfType("response.create").Any(), "a new response");
        Assert.Contains(SpineAIFunctionResult.InvalidArgumentsError, _socket.OfType("conversation.item.create").Single().GetProperty("item").GetProperty("output").GetString());
        Assert.False(ran);
    }

    [Fact]
    public async Task A_turn_past_the_features_rounds_answers_the_model_instead_of_calling()
    {
        _tokens.Body = TokenWithShowTime.Replace("\"maxMinutes\": 3,", "\"maxMinutes\": 3, \"maxToolRounds\": 2,");
        var calls = 0;
        _options.Functions.Add(AIFunctionFactory.Create(() => { calls++; return "12:00"; }, "show_time", "Says what time it is."));
        await ConnectAsync();

        foreach (var round in new[] { "r1", "r2", "r3" })
            _socket.Push(new { type = "response.function_call_arguments.done", response_id = round, call_id = "c_" + round, name = "show_time", arguments = "{}" });
        await Until(() => _socket.OfType("conversation.item.create").Count() == 3, "three answers");

        Assert.Equal(2, calls);
        // The calls run side by side, so whichever round came third is the one refused.
        Assert.Single(_socket.OfType("conversation.item.create"), m => m.GetProperty("item").GetProperty("output").GetString()!.Contains("refused"));

        // A new turn of the user starts the count again.
        _socket.Push(new { type = "input_audio_buffer.committed", item_id = "u2" });
        _socket.Push(new { type = "response.function_call_arguments.done", response_id = "r4", call_id = "c_r4", name = "show_time", arguments = "{}" });
        await Until(() => calls == 3, "the new turn's call");
    }

    [Fact]
    public async Task A_rate_limited_forward_tells_the_model_why()
    {
        _tokens.Body = TokenWithFunctions;
        _tokens.Function = (HttpStatusCode.TooManyRequests, "{}");
        await ConnectAsync();

        var output = await CallAsync("c1", "get_my_bookings");

        Assert.Contains("refused", output.GetProperty("output").GetString());
        Assert.Contains("Too many function calls", output.GetProperty("output").GetString());
    }

    [Fact]
    public async Task A_forward_carries_the_users_time_zone_and_conversation()
    {
        _tokens.Body = TokenWithFunctions;
        await ConnectAsync();

        await CallAsync("c1", "get_my_bookings");

        var (forwarded, _) = _tokens.FunctionCalls.Single();
        Assert.False(string.IsNullOrEmpty(forwarded.Headers.GetValues("Spine-Time-Zone").Single()));
        Assert.Matches("^[0-9a-f]{32}$", forwarded.Headers.GetValues("Spine-Conversation").Single());
    }

    [Fact]
    public async Task A_refused_forward_tells_the_model_to_ask_for_sign_in()
    {
        _tokens.Body = TokenWithFunctions;
        _tokens.Function = (HttpStatusCode.Forbidden, """{ "off": "signInRequired" }""");
        await ConnectAsync();

        var output = await CallAsync("c1", "get_my_bookings");

        Assert.Contains(SpineAIFunctionResult.SignInRequiredError, output.GetProperty("output").GetString());
    }

    [Fact]
    public async Task The_sessions_order_switches_the_side_of_a_function_both_have()
    {
        _tokens.Body = TokenWithFunctions;
        _options.Functions.Add("show_time", "Says the time on the phone.", () => "12:00 on the phone");
        await ConnectAsync();

        Assert.Contains("on the phone", (await CallAsync("c1", "show_time")).GetProperty("output").GetString());
        Assert.Empty(_tokens.FunctionCalls);

        _session.Prefer("show_time", SpineAIFunctionSide.Server);
        await Until(() => _socket.OfType("session.update").Count() == 2, "the tools declared again");

        Assert.Contains("from the server", (await CallAsync("c2", "show_time")).GetProperty("output").GetString());
        Assert.Single(_tokens.FunctionCalls);
    }

    [Fact]
    public async Task A_device_function_the_app_lacks_is_not_declared_and_answers_not_found()
    {
        _tokens.Body = TokenWithFunctions;
        await ConnectAsync();

        await Until(() => _socket.OfType("session.update").Any(), "a session.update");
        var names = _socket.OfType("session.update").Single().GetProperty("session").GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString());
        Assert.DoesNotContain("device_only", names);
        Assert.Contains("notFound", (await CallAsync("c1", "device_only")).GetProperty("output").GetString());
    }

    [Fact]
    public async Task Ending_on_goodbye_gives_the_model_a_tool_to_hang_up_with()
    {
        _session.EndsOnGoodbye = true;
        await ConnectAsync();

        await Until(() => _socket.OfType("session.update").Any(), "a session.update");
        var tools = _socket.OfType("session.update").Single().GetProperty("session").GetProperty("tools");
        Assert.Contains(tools.EnumerateArray(), t => t.GetProperty("name").GetString() == VoiceSession.EndConversationTool);
    }

    [Fact]
    public async Task Without_it_the_model_gets_no_such_tool()
    {
        await ConnectAsync();
        await Task.Delay(50);

        Assert.DoesNotContain(_socket.OfType("session.update"), u => u.GetProperty("session").GetProperty("tools").EnumerateArray()
            .Any(t => t.GetProperty("name").GetString() == VoiceSession.EndConversationTool));
    }

    [Fact]
    public async Task A_goodbye_ends_the_session_once_the_farewell_has_played()
    {
        _session.EndsOnGoodbye = true;
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = VoiceSession.EndConversationTool, arguments = "{}" });
        await Until(() => _socket.OfType("response.create").Any(), "the farewell asked for");
        Assert.True(_session.IsConnected);

        // The model says goodbye: the session stays until the answer has been heard to its end.
        _socket.Push(new { type = "response.created", response = new { id = "r2" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a2", delta = Audio(2400) });
        _socket.Push(new { type = "response.output_audio.done", item_id = "a2" });
        _socket.Push(new { type = "response.done", response = new { id = "r2", status = "completed" } });
        await Until(() => _audio.IsPlaying, "the farewell queued");
        _time.Advance(TimeSpan.FromMilliseconds(500));
        Assert.True(_session.IsConnected);

        _audio.Render(4800, 48_000);
        for (var i = 0; i < 3; i++)
            _time.Advance(TimeSpan.FromMilliseconds(100));
        await Task.Delay(50);
        Assert.True(_session.IsConnected);            // the last word is still in the speaker
        for (var i = 0; i < 6; i++)
            _time.Advance(TimeSpan.FromMilliseconds(100));     // the session's tick, ten times a second
        await Until(() => _ended.Count == 1, "ended");
        Assert.Equal(VoiceSessionEnd.Goodbye, _ended[0].Reason);
        Assert.False(_session.IsConnected);
    }

    [Fact]
    public async Task A_goodbye_said_with_the_hang_up_is_the_farewell_and_no_second_one_is_asked_for()
    {
        _session.EndsOnGoodbye = true;
        await ConnectAsync();

        // One response: the model says goodbye and calls the tool.
        _socket.Push(new { type = "response.created", response = new { id = "r1" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a1", delta = Audio(2400) });
        _socket.Push(new { type = "response.output_audio.done", item_id = "a1" });
        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = VoiceSession.EndConversationTool, arguments = "{}" });
        await Until(() => _socket.OfType("conversation.item.create").Any(), "the tool's output");
        _socket.Push(new { type = "response.done", response = new { id = "r1", status = "completed" } });
        await Until(() => _audio.IsPlaying, "the goodbye queued");
        await _socket.Handled();

        _audio.Render(4800, 48_000);
        for (var i = 0; i < 9; i++)
            _time.Advance(TimeSpan.FromMilliseconds(100));
        await Until(() => _ended.Count == 1, "ended");

        Assert.Empty(_socket.OfType("response.create"));
        Assert.Equal(VoiceSessionEnd.Goodbye, _ended[0].Reason);
    }

    [Fact]
    public async Task Saying_goodbye_back_neither_cuts_the_farewell_nor_keeps_the_call()
    {
        _session.EndsOnGoodbye = true;
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = VoiceSession.EndConversationTool, arguments = "{}" });
        await Until(() => _socket.OfType("response.create").Any(), "the farewell asked for");
        Assert.Single(_socket.OfType("input_audio_buffer.clear"));
        _socket.Push(new { type = "response.created", response = new { id = "r2" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a2", delta = Audio(2400) });
        await Until(() => _audio.IsPlaying, "the farewell playing");

        // The user says goodbye back: nothing of it is sent, and the provider's late speech_started cuts nothing.
        var sent = _socket.OfType("input_audio_buffer.append").Count();
        _audio.Capture(Signals.Sine(440, 48_000, 9600, 0.3f), 48_000);
        _socket.Push(new { type = "input_audio_buffer.speech_started" });
        _socket.Push(new { type = "response.output_audio.done", item_id = "a2" });
        _socket.Push(new { type = "response.done", response = new { id = "r2", status = "completed" } });
        await Task.Delay(50);
        Assert.True(_audio.IsPlaying);
        Assert.Equal(sent, _socket.OfType("input_audio_buffer.append").Count());
        Assert.Empty(_socket.OfType("response.cancel"));

        _audio.Render(4800, 48_000);
        for (var i = 0; i < 10; i++)
            _time.Advance(TimeSpan.FromMilliseconds(100));
        await Until(() => _ended.Count == 1, "ended");
        Assert.Equal(VoiceSessionEnd.Goodbye, _ended[0].Reason);
    }

    [Fact]
    public async Task The_stop_button_still_keeps_the_conversation_going()
    {
        _session.EndsOnGoodbye = true;
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = VoiceSession.EndConversationTool, arguments = "{}" });
        await Until(() => _socket.OfType("response.create").Any(), "the farewell asked for");
        _socket.Push(new { type = "response.created", response = new { id = "r2" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a2", delta = Audio(2400) });
        await Until(() => _audio.IsPlaying, "the farewell playing");

        _session.Interrupt();
        _socket.Push(new { type = "response.done", response = new { id = "r2", status = "cancelled" } });
        await Until(() => !_audio.IsPlaying, "cut off");
        _time.Advance(TimeSpan.FromSeconds(1));
        await Task.Delay(50);

        Assert.True(_session.IsConnected);
        Assert.Empty(_ended);
    }

    [Fact]
    public async Task An_unknown_tool_answers_with_an_error_so_the_model_can_say_so()
    {
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = "launch_rocket", arguments = "{}" });

        await Until(() => _socket.OfType("conversation.item.create").Any(), "an output");
        Assert.Contains("launch_rocket", _socket.OfType("conversation.item.create").Single().GetProperty("item").GetProperty("output").GetString());
    }

    [Fact]
    public async Task Push_to_talk_clears_then_commits_and_asks_for_the_answer()
    {
        await ConnectAsync();

        _session.BeginTurn();
        _audio.Capture(new float[2400], 24_000);    // 100 ms
        _session.EndTurn();

        await Until(() => _socket.OfType("response.create").Any(), "a response");
        var types = _socket.Sent.Select(m => m.GetProperty("type").GetString()).ToList();
        Assert.True(types.IndexOf("input_audio_buffer.clear") < types.IndexOf("input_audio_buffer.commit"));
        Assert.True(types.IndexOf("input_audio_buffer.commit") < types.IndexOf("response.create"));
    }

    [Fact]
    public async Task Text_goes_in_the_transcript_and_to_the_model()
    {
        await ConnectAsync();

        await _session.SendTextAsync("Vad är klockan?");

        await Until(() => _socket.OfType("response.create").Any(), "a response");
        var item = _socket.OfType("conversation.item.create").Single().GetProperty("item");
        Assert.Equal("Vad är klockan?", item.GetProperty("content")[0].GetProperty("text").GetString());
        Assert.Equal("Vad är klockan?", _session.Transcript.Single().Text);
    }

    [Fact]
    public async Task The_session_ends_itself_at_the_servers_limit()
    {
        await ConnectAsync();

        _time.Advance(TimeSpan.FromMinutes(3));

        await Until(() => _ended.Count == 1, "ended");
        Assert.Equal(VoiceSessionEnd.TimeLimit, _ended[0].Reason);
        Assert.True(_socket.Closed);
        Assert.False(_audio.IsRunning);
        Assert.Equal(VoiceState.Idle, _session.State);
    }

    [Fact]
    public async Task The_provider_hanging_up_ends_the_session()
    {
        await ConnectAsync();

        _socket.Hangup();

        await Until(() => _ended.Count == 1, "ended");
        Assert.Equal(VoiceSessionEnd.Provider, _ended[0].Reason);
        Assert.False(_session.IsConnected);
    }

    [Fact]
    public async Task Ending_closes_everything_once()
    {
        await ConnectAsync();

        await _session.EndAsync();
        await _session.EndAsync();

        Assert.Equal([(VoiceSessionEnd.User, (Exception?)null)], _ended);
        Assert.True(_socket.Closed);
        Assert.False(_audio.IsRunning);
    }

    [Fact]
    public async Task A_slow_tool_does_not_hold_up_the_answer_or_an_interruption()
    {
        var release = new TaskCompletionSource<string>();
        _options.Functions.Add(AIFunctionFactory.Create(() => release.Task, "slow", "Takes its time."));
        await ConnectAsync();

        _socket.Push(new { type = "response.function_call_arguments.done", call_id = "c1", name = "slow", arguments = "{}" });
        _socket.Push(new { type = "response.created", response = new { id = "r2" } });
        _socket.Push(new { type = "response.output_audio.delta", item_id = "a2", delta = Audio(2400) });

        await Until(() => _audio.IsPlaying, "the answer queued while the tool runs");
        release.SetResult("done");
        await Until(() => _socket.OfType("conversation.item.create").Any(), "the tool's answer");
    }

    [Fact]
    public async Task A_provider_that_hangs_up_at_once_ends_a_connected_session()
    {
        _socket.Hangup();

        await _session.ConnectAsync("Voice");

        await Until(() => _ended.Count == 1, "ended");
        Assert.Equal(VoiceSessionEnd.Provider, _ended[0].Reason);
        Assert.False(_session.IsConnected);
        Assert.False(_audio.IsRunning);
    }

    [Fact]
    public async Task An_event_the_session_cannot_read_is_skipped()
    {
        await ConnectAsync();

        _socket.Push(new { type = "response.output_audio.delta", item_id = "a1", delta = "not base64!" });
        _socket.Push(new { type = "response.created", response = new { id = "r1" } });

        await Until(() => _session.State == VoiceState.Thinking, "the next event still handled");
        Assert.Empty(_ended);
    }

    [Fact]
    public async Task A_new_conversation_starts_with_an_empty_transcript()
    {
        await ConnectAsync();
        await _session.SendTextAsync("Hej!");
        await _session.EndAsync();

        await ConnectAsync();

        Assert.Empty(_session.Transcript);
    }
}
