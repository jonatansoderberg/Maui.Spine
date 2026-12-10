namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The console line for an attached property set where the platform cannot act on it: written the first time a
/// feature is asked for, and never again, however many elements carry the property.
/// </summary>
internal static class Unsupported
{
    static readonly HashSet<string> Said = [];

    /// <summary>Where the lines go; the console unless a test takes them.</summary>
    internal static Action<string> Write { get; set; } = Console.WriteLine;

    /// <summary>
    /// Says once that <paramref name="feature"/> does nothing here. <paramref name="why"/> ends the sentence:
    /// what it needs, and the <c>IsSupported</c> to ask.
    /// </summary>
    /// <returns>Whether this call wrote the line.</returns>
    internal static bool Say(string feature, string why)
    {
        lock (Said)
        {
            if (!Said.Add(feature))
                return false;
        }

        Write($"[Spine] {feature} does nothing on this platform: {why}");
        return true;
    }
}
