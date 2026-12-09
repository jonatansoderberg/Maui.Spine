namespace Plugin.Maui.Spine.Controls;

/// <summary>What a row does when the app said nothing: the answers that have more than one level.</summary>
static class SpineRowDefaults
{
    /// <summary>
    /// Whether a detail that does not fit rolls: the row's own word, else the app's
    /// (<c>SpineRowStyleOptions.DetailMarquee</c>), and never while Reduce Motion is on.
    /// </summary>
    internal static bool RollsDetail(bool? row, bool options, bool reducedMotion) => (row ?? options) && !reducedMotion;

    /// <summary>
    /// Whether an entry row checks spelling, or predicts text: the app's word when it gave one, else on unless the
    /// field holds an address or a password, which no dictionary knows.
    /// </summary>
    internal static bool Corrects(bool? app, bool isAddress, bool isPassword) => app ?? !(isAddress || isPassword);
}
