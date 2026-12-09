using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary><c>Svg</c>, the former name of a menu row's <c>Icon</c>, still reads and writes the same value.</summary>
public class MenuIconAliasTests
{
    [Fact]
    public void A_menu_action_takes_its_icon_from_the_constructor()
    {
        Assert.Equal("Share.svg", new MenuAction("Share", "Share.svg").Icon);
        Assert.Null(new MenuAction("Share").Icon);
    }

#pragma warning disable CS0618 // The obsolete name is what is tested.
    [Fact]
    public void Svg_on_a_menu_action_is_its_icon()
    {
        var action = new MenuAction("Share") { Svg = "Share.svg" };
        Assert.Equal("Share.svg", action.Icon);

        action.Icon = "Send.svg";
        Assert.Equal("Send.svg", action.Svg);
    }

    [Fact]
    public void Setting_svg_on_a_menu_action_announces_icon()
    {
        var action = new MenuAction("Share", "Share.svg");
        var changed = new List<string?>();
        action.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        action.Svg = "Send.svg";
        action.Svg = "Send.svg";

        Assert.Equal([nameof(MenuAction.Icon)], changed);
    }

    [Fact]
    public void Svg_on_a_submenu_is_its_icon()
    {
        var menu = new SubMenu("Sort", "Sort.svg");
        Assert.Equal("Sort.svg", menu.Svg);

        var changed = new List<string?>();
        menu.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        menu.Svg = "Filter.svg";

        Assert.Equal("Filter.svg", menu.Icon);
        Assert.Equal([nameof(SubMenu.Icon)], changed);
    }
#pragma warning restore CS0618
}
