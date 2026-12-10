using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>A desktop setting: the platform's own option when set, else the one under <c>options.Desktop</c>, else the default.</summary>
public class DesktopSettingTests
{
    [Fact]
    public void Platform_wins_over_common()
    {
        Assert.False(DesktopSetting.Resolve<bool>(false, true, true));
        Assert.Equal(900, DesktopSetting.Resolve<int>(900, 700, 500));
        Assert.Equal("platform", DesktopSetting.Resolve("platform", "common"));
    }

    [Fact]
    public void Common_applies_when_the_platform_is_not_set()
    {
        Assert.True(DesktopSetting.Resolve<bool>(null, true, false));
        Assert.Equal(700, DesktopSetting.Resolve<int>(null, 700, 500));
        Assert.Equal(700, DesktopSetting.Resolve<int>(null, 700));
        Assert.Equal("common", DesktopSetting.Resolve(null, "common"));
    }

    [Fact]
    public void An_empty_platform_text_counts_as_not_set()
    {
        Assert.Equal("common", DesktopSetting.Resolve("", "common"));
    }

    [Fact]
    public void The_default_applies_when_neither_is_set()
    {
        Assert.False(DesktopSetting.Resolve<bool>(null, null, false));
        Assert.Equal(500, DesktopSetting.Resolve<int>(null, null, 500));
        Assert.Null(DesktopSetting.Resolve<int>(null, null));
        Assert.Equal("", DesktopSetting.Resolve(null, null));
        Assert.Equal("App", DesktopSetting.Resolve("", "", "App"));
    }

    [Fact]
    public void A_platform_value_equal_to_the_default_still_wins()
    {
        // The app wrote `options.Windows.CloseToBackground = false` under a desktop that says true.
        Assert.False(DesktopSetting.Resolve<bool>(false, true, false));
        Assert.Equal(0, DesktopSetting.Resolve<int>(0, 400, 0));
    }
}
