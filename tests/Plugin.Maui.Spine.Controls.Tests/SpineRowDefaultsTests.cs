using Xunit;

namespace Plugin.Maui.Spine.Controls.Tests;

public class SpineRowDefaultsTests
{
    [Theory]
    // Nothing said anywhere: the detail rolls.
    [InlineData(null, true, false, true)]
    // The app turned it off for every row.
    [InlineData(null, false, false, false)]
    // The row's own word wins over the app's, both ways.
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, false)]
    // Reduce Motion stops it whoever asked.
    [InlineData(null, true, true, false)]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, true, false)]
    public void RollsDetail_RowThenOptionsAndNeverWithReducedMotion(bool? row, bool options, bool reducedMotion, bool expected) =>
        Assert.Equal(expected, SpineRowDefaults.RollsDetail(row, options, reducedMotion));

    [Theory]
    // Plain text: spelling and prediction as the platform has them.
    [InlineData(null, false, false, true)]
    // An address or a password: off without a word from the app.
    [InlineData(null, true, false, false)]
    [InlineData(null, false, true, false)]
    [InlineData(null, true, true, false)]
    // The app's word wins, also "on" for an address, which is the default's own value.
    [InlineData(true, true, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(false, false, false, false)]
    public void Corrects_AppThenWhatTheFieldHolds(bool? app, bool isAddress, bool isPassword, bool expected) =>
        Assert.Equal(expected, SpineRowDefaults.Corrects(app, isAddress, isPassword));
}
