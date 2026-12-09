namespace Plugin.Maui.Spine.Controls;

/// <summary>Raised by a <see cref="ColorSwatches"/> when its selection changes.</summary>
/// <param name="oldItem">The disc selected before; <see langword="null"/> for none.</param>
/// <param name="newItem">The disc selected now; <see langword="null"/> when the colour is none of the discs'.</param>
/// <param name="oldColor">The colour selected before.</param>
/// <param name="newColor">The colour selected now.</param>
/// <param name="isUserInitiated">Whether the user picked a disc.</param>
public sealed class ColorSelectionChangedEventArgs(
    ColorSwatch? oldItem, ColorSwatch? newItem, Color? oldColor, Color? newColor, bool isUserInitiated) : EventArgs
{
    /// <summary>The disc selected before; <see langword="null"/> for none.</summary>
    public ColorSwatch? OldItem { get; } = oldItem;

    /// <summary>The disc selected now; <see langword="null"/> when the colour is none of the discs'.</summary>
    public ColorSwatch? NewItem { get; } = newItem;

    /// <summary>The colour selected before.</summary>
    public Color? OldColor { get; } = oldColor;

    /// <summary>The colour selected now.</summary>
    public Color? NewColor { get; } = newColor;

    /// <summary>
    /// <see langword="true"/> when the user picked a disc; <see langword="false"/> when a binding or code set the
    /// colour or the item.
    /// </summary>
    public bool IsUserInitiated { get; } = isUserInitiated;
}
