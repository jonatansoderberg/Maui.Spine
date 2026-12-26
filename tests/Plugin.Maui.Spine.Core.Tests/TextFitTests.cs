using Plugin.Maui.Spine.Presentation;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>A font where every character is as wide as half its size, so 20 points give 10 a character.</summary>
public class TextFitTests
{
    const double Full = 20, Smallest = 15, LineHeight = 24;

    static TextFit Fit(string text, double across, int lines = 1, bool whole = false, double down = double.PositiveInfinity) =>
        TextFit.Find(text, across, down, Full, Smallest, LineHeight, lines, whole, part => part.Length * Full / 2);

    [Fact]
    public void A_text_with_room_keeps_its_size() => Assert.Equal(new TextFit(Full, 1), Fit("ten letter", 100));

    [Fact]
    public void Nobody_has_said_how_much_room_there_is() => Assert.Equal(new TextFit(Full, 1), Fit("a very long text indeed", double.PositiveInfinity));

    [Fact]
    public void A_little_too_long_gets_a_little_smaller() => Assert.Equal(new TextFit(16, 1), Fit("ten letter", 80, lines: 2));

    [Fact]
    public void One_line_stops_at_the_smallest_size() => Assert.Equal(new TextFit(Smallest, 1), Fit("ten letter", 40));

    [Fact]
    public void More_lines_when_smaller_is_not_enough()
    {
        var fit = Fit("Masthamna International Meet", 160, lines: 2);

        Assert.Equal(2, fit.Lines);
        Assert.InRange(fit.Size, Smallest, Full);
        // "Masthamna" and "International Meet", 18 characters, share the two lines.
        Assert.True(18 * fit.Size / 2 <= 160);
    }

    [Fact]
    public void Two_lines_keep_to_the_height_of_the_row()
    {
        var fit = Fit("Masthamna International Meet", 160, lines: 2, down: 40);

        Assert.Equal(2, fit.Lines);
        Assert.True(2 * LineHeight * fit.Size / Full <= 40.001);
    }

    [Fact]
    public void A_row_too_low_for_two_lines_gets_one() => Assert.Equal(new TextFit(Smallest, 1), Fit("Masthamna International Meet", 160, lines: 2, down: 30));

    [Fact]
    public void No_word_is_broken_for_another_line() => Assert.Equal(new TextFit(Smallest, 1), Fit("Internationalmeeting x", 100, lines: 2));

    [Fact]
    public void A_text_longer_than_its_lines_has_them_all_at_the_smallest_size() =>
        Assert.Equal(new TextFit(Smallest, 2), Fit("one two three four five six seven eight nine ten eleven", 80, lines: 2));

    [Fact]
    public void A_time_gets_as_small_as_it_has_to() => Assert.Equal(new TextFit(8, 1), Fit("1:02:45,37", 40, lines: 3, whole: true));

    [Fact]
    public void Only_spaces_are_no_words() => Assert.Equal(new TextFit(Smallest, 1), Fit("          ", 20, lines: 2));
}
