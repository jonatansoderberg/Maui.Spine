using Android.Text;
using Android.Util;
using Android.Widget;
using Size = Microsoft.Maui.Graphics.Size;

namespace Plugin.Maui.Spine.Presentation;

public sealed partial class FitLabel
{
    readonly Dictionary<string, double> _widths = [];
    string? _text;
    float _full, _shown;

    partial void ShowFitted(Size room)
    {
        if (Handler?.PlatformView is not TextView label || FormattedText is not null || label.Text is not { Length: > 0 } text)
            return;

        // The size on the label is the one put there last time, or the app's: MAUI has set it (again).
        if (_full == 0 || Math.Abs(label.TextSize - _shown) > 0.01f)
        {
            _full = label.TextSize;
            _widths.Clear();
        }

        if (_text != text)
        {
            _text = text;
            _widths.Clear();
        }

        var density = label.Resources?.DisplayMetrics?.Density ?? 1;
        using var paint = new TextPaint(label.Paint) { TextSize = _full };
        double WidthOf(string part) => _widths.TryGetValue(part, out var width) ? width : _widths[part] = paint.MeasureText(part);

        // A pixel to spare: a TextView renders slightly wider than its paint says.
        var fit = FitIn(text, new(room.Width * density - 1, room.Height * density), _full, paint.FontSpacing, WidthOf);
        _shown = (float)fit.Size;

        // Asked first: each of these starts the layout over.
        if (Math.Abs(label.TextSize - _shown) > 0.01f)
            label.SetTextSize(ComplexUnitType.Px, _shown);
        if (label.MaxLines != fit.Lines)
        {
            label.SetSingleLine(fit.Lines == 1);
            label.SetMaxLines(fit.Lines);
        }
    }
}
