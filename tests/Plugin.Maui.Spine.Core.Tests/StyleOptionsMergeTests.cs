using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>
/// The cascade of the style options: the control's own, then the app-wide ones, then the type's defaults, for
/// every kind of property an options type has.
/// </summary>
public class StyleOptionsMergeTests
{
    private enum Weight { Regular, Bold }

    private readonly record struct Inset(double Horizontal, double Vertical);

    private sealed record Tint(string Hex);

    private sealed class Options
    {
        public double Size { get; set; } = 32;
        public double? Padding { get; set; }
        public double? LineScale { get; set; } = 1.5;
        public bool ShowBadges { get; set; } = true;
        public bool AsDot { get; set; }
        public string? FontFamily { get; set; }
        public Weight Weight { get; set; }
        public Inset Inset { get; set; } = new(16, 8);
        public Tint? TitleColor { get; set; }
        public double[] Widths { get; set; } = [1, 2];
        public int ReadOnly => 7;
        public double Internal { get; internal set; } = 1;
    }

    private static Options Resolve(Options own, Options appWide)
    {
        var effective = new Options
        {
            Size = own.Size, Padding = own.Padding, LineScale = own.LineScale, ShowBadges = own.ShowBadges, AsDot = own.AsDot,
            FontFamily = own.FontFamily, Weight = own.Weight, Inset = own.Inset, TitleColor = own.TitleColor, Internal = own.Internal, Widths = own.Widths,
        };
        StyleOptionsMerge.Inherit(effective, appWide, new Options());
        return effective;
    }

    [Fact]
    public void Own_options_that_say_nothing_take_everything_from_the_app()
    {
        var app = new Options
        {
            Size = 24, Padding = 2, LineScale = null, ShowBadges = false, AsDot = true,
            FontFamily = "OpenSans", Weight = Weight.Bold, Inset = new(12, 6), TitleColor = new("#111111"),
        };

        var effective = Resolve(new Options(), app);

        Assert.Equal(24, effective.Size);
        Assert.Equal(2, effective.Padding);
        Assert.Null(effective.LineScale);
        Assert.False(effective.ShowBadges);
        Assert.True(effective.AsDot);
        Assert.Equal("OpenSans", effective.FontFamily);
        Assert.Equal(Weight.Bold, effective.Weight);
        Assert.Equal(new Inset(12, 6), effective.Inset);
        Assert.Equal(new Tint("#111111"), effective.TitleColor);
    }

    [Fact]
    public void A_colour_of_its_own_keeps_the_apps_sizes_fonts_and_switches()
    {
        var app = new Options { Size = 24, ShowBadges = false, FontFamily = "OpenSans", Inset = new(12, 6) };

        var effective = Resolve(new Options { TitleColor = new("#FF3B30") }, app);

        Assert.Equal(new Tint("#FF3B30"), effective.TitleColor);
        Assert.Equal(24, effective.Size);
        Assert.False(effective.ShowBadges);
        Assert.Equal("OpenSans", effective.FontFamily);
        Assert.Equal(new Inset(12, 6), effective.Inset);
    }

    [Fact]
    public void A_number_of_its_own_wins_over_the_apps()
    {
        var effective = Resolve(new Options { Size = 40, Padding = 4, LineScale = 2 }, new Options { Size = 24, Padding = 2, LineScale = 1 });

        Assert.Equal(40, effective.Size);
        Assert.Equal(4, effective.Padding);
        Assert.Equal(2, effective.LineScale);
    }

    [Fact]
    public void A_switch_of_its_own_wins_over_the_apps()
    {
        var effective = Resolve(new Options { ShowBadges = false, AsDot = true }, new Options());

        Assert.False(effective.ShowBadges);
        Assert.True(effective.AsDot);
    }

    [Fact]
    public void A_font_an_enum_and_a_struct_of_its_own_win_over_the_apps()
    {
        var app = new Options { FontFamily = "OpenSans", Weight = Weight.Regular, Inset = new(12, 6) };

        var effective = Resolve(new Options { FontFamily = "Brandon", Weight = Weight.Bold, Inset = new(20, 10) }, app);

        Assert.Equal("Brandon", effective.FontFamily);
        Assert.Equal(Weight.Bold, effective.Weight);
        Assert.Equal(new Inset(20, 10), effective.Inset);
    }

    [Fact]
    public void A_nullable_number_set_to_nothing_wins_over_the_apps_when_the_default_is_a_number()
    {
        var effective = Resolve(new Options { LineScale = null }, new Options { LineScale = 2 });

        Assert.Null(effective.LineScale);
    }

    [Fact]
    public void An_array_left_at_its_default_is_the_apps_and_one_of_its_own_wins()
    {
        var app = new Options { Widths = [3, 4, 5] };

        Assert.Equal([3, 4, 5], Resolve(new Options(), app).Widths);
        Assert.Equal([9], Resolve(new Options { Widths = [9] }, app).Widths);
    }

    [Fact]
    public void What_neither_sets_is_the_types_default()
    {
        var effective = Resolve(new Options { TitleColor = new("#FF3B30") }, new Options { FontFamily = "OpenSans" });

        Assert.Equal(32, effective.Size);
        Assert.True(effective.ShowBadges);
        Assert.Equal(new Inset(16, 8), effective.Inset);
        Assert.Null(effective.Padding);
    }

    [Fact]
    public void A_value_equal_to_the_default_counts_as_not_set()
    {
        // The one thing the cascade cannot say: "back to the default" where the app changed it.
        var effective = Resolve(new Options { ShowBadges = true, Size = 32 }, new Options { ShowBadges = false, Size = 24 });

        Assert.False(effective.ShowBadges);
        Assert.Equal(24, effective.Size);
    }

    [Fact]
    public void Properties_without_a_public_setter_are_left_alone()
    {
        var effective = Resolve(new Options(), new Options { Internal = 5 });

        Assert.Equal(1, effective.Internal);
    }

    [Fact]
    public void The_apps_options_are_not_changed()
    {
        var app = new Options { Size = 24 };

        Resolve(new Options { Size = 40, FontFamily = "Brandon" }, app);

        Assert.Equal(24, app.Size);
        Assert.Null(app.FontFamily);
    }
}
