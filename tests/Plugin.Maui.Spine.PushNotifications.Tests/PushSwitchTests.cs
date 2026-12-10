using Plugin.Maui.Spine.PushNotifications.Services;
using Xunit;

namespace Plugin.Maui.Spine.PushNotifications.Tests;

public class PushSwitchTests
{
    private bool _off;
    private PushStatus _status = PushStatus.NotDetermined;
    private int _changes;

    private PushSwitch Create()
    {
        var push = new PushSwitch(() => _off, off => _off = off, () => _status);
        push.Changed += () => _changes++;
        push.Check();
        return push;
    }

    [Theory]
    [InlineData(PushStatus.Authorized, true)]
    [InlineData(PushStatus.Provisional, true)]
    [InlineData(PushStatus.NotDetermined, false)]
    [InlineData(PushStatus.Denied, false)]
    [InlineData(PushStatus.Unsupported, false)]
    public void On_follows_the_permission_until_the_user_chooses(PushStatus status, bool on)
    {
        _status = status;

        Assert.Equal(on, Create().IsOn);
    }

    [Fact]
    public async Task Turning_off_unregisters_and_is_remembered()
    {
        _status = PushStatus.Authorized;
        var push = Create();
        var unregistered = 0;

        var on = await push.SetAsync(false, () => throw new InvalidOperationException("asked"), () => { unregistered++; return Task.CompletedTask; });

        Assert.False(on);
        Assert.False(push.IsOn);
        Assert.True(push.IsTurnedOff);
        Assert.True(_off);
        Assert.Equal(1, unregistered);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task The_choice_is_stored_before_the_device_is_unregistered()
    {
        _status = PushStatus.Authorized;
        var push = Create();
        bool? offWhileUnregistering = null;

        await push.SetAsync(false, () => Task.CompletedTask, () => { offWhileUnregistering = push.IsTurnedOff; return Task.CompletedTask; });

        Assert.True(offWhileUnregistering);
    }

    [Fact]
    public async Task Turning_on_asks_and_is_on_when_the_system_allows()
    {
        var push = Create();

        var on = await push.SetAsync(true, () => { _status = PushStatus.Authorized; return Task.CompletedTask; }, () => throw new InvalidOperationException("unregistered"));

        Assert.True(on);
        Assert.False(push.IsTurnedOff);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task Turning_on_stays_off_when_the_system_denies()
    {
        var push = Create();

        var on = await push.SetAsync(true, () => { _status = PushStatus.Denied; return Task.CompletedTask; }, () => Task.CompletedTask);

        Assert.False(on);
        Assert.False(push.IsTurnedOff);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task Turning_on_after_off_is_on_again_without_a_new_permission()
    {
        _status = PushStatus.Authorized;
        var push = Create();
        await push.SetAsync(false, () => Task.CompletedTask, () => Task.CompletedTask);

        var on = await push.SetAsync(true, () => Task.CompletedTask, () => Task.CompletedTask);

        Assert.True(on);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void A_permission_changed_in_the_settings_is_announced_once()
    {
        _status = PushStatus.Authorized;
        var push = Create();

        _status = PushStatus.Denied;
        push.Check();
        push.Check();

        Assert.False(push.IsOn);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void Nothing_is_announced_when_nothing_changed()
    {
        _status = PushStatus.Authorized;
        var push = Create();

        push.Check();

        Assert.Equal(0, _changes);
    }

    [Fact]
    public void A_permission_given_back_while_turned_off_changes_the_status_only()
    {
        _off = true;
        _status = PushStatus.Denied;
        var push = Create();

        _status = PushStatus.Authorized;
        push.Check();

        Assert.False(push.IsOn);
        Assert.Equal(1, _changes);
    }
}
