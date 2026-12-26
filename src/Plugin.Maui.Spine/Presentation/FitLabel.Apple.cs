#if IOS || MACCATALYST

using Foundation;
using UIKit;

namespace Plugin.Maui.Spine.Presentation;

public sealed partial class FitLabel
{
    readonly Dictionary<string, double> _widths = [];
    string? _text;
    UIFont? _full, _shown;

    partial void ShowFitted(Size room)
    {
        if (Handler?.PlatformView is not UILabel label || FormattedText is not null || label.Text is not { Length: > 0 } text)
            return;

        // The font on the label is the one put there last time, or the app's: MAUI has set it (again).
        if (_full is null || _shown is null || !label.Font.IsEqual(_shown))
        {
            _full = label.Font;
            _widths.Clear();
        }

        if (_text != text)
        {
            _text = text;
            _widths.Clear();
        }

        // Half a point to spare: the label's own measuring rounds.
        var fit = FitIn(text, new(room.Width - 0.5, room.Height), _full.PointSize, _full.LineHeight, WidthOf);
        _shown = Math.Abs(fit.Size - _full.PointSize) < 0.05 ? _full : _full.WithSize((nfloat)fit.Size);

        if (!label.Font.IsEqual(_shown))
            label.Font = _shown;
        if (label.Lines != fit.Lines)
            label.Lines = fit.Lines;
    }

    double WidthOf(string part)
    {
        if (_widths.TryGetValue(part, out var width))
            return width;

        using var text = new NSString(part);
        return _widths[part] = text.GetSizeUsingAttributes(new UIStringAttributes { Font = _full, KerningAdjustment = (float)CharacterSpacing }).Width;
    }
}

#endif
