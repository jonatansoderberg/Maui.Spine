namespace Plugin.Maui.Spine.PushNotifications.Services;

/// <summary>
/// The user's own on/off for push, over the system's permission: on only when the user has not turned it off
/// here and the system allows notifications. It remembers what the user chose and says when either half changes.
/// </summary>
/// <param name="readOff">Reads the stored choice: <see langword="true"/> when the user turned push off.</param>
/// <param name="writeOff">Stores the choice.</param>
/// <param name="status">The system's permission right now.</param>
internal sealed class PushSwitch(Func<bool> readOff, Action<bool> writeOff, Func<PushStatus> status)
{
    private (bool IsOn, PushStatus Status)? _seen;

    /// <summary>Whether the user turned push off here. The system's permission has no say in it.</summary>
    public bool IsTurnedOff => readOff();

    public bool IsOn => !readOff() && status() is PushStatus.Authorized or PushStatus.Provisional;

    /// <summary>Raised when <see cref="IsOn"/> or the system's permission is not what it was at the last <see cref="Check"/>.</summary>
    public event Action? Changed;

    /// <summary>
    /// Stores the choice first, so that nothing registers the device again while it is being unregistered,
    /// then asks for the permission and registers, or unregisters.
    /// </summary>
    public async Task<bool> SetAsync(bool on, Func<Task> requestAndRegister, Func<Task> unregister)
    {
        writeOff(!on);
        Check();

        await (on ? requestAndRegister() : unregister());

        Check();
        return IsOn;
    }

    /// <summary>Looks at the switch and the permission again. The first look only remembers what it saw.</summary>
    public void Check()
    {
        var now = (IsOn, status());
        if (_seen == now)
            return;

        var first = _seen is null;
        _seen = now;

        if (!first)
            Changed?.Invoke();
    }
}
