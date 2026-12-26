namespace Plugin.Maui.Spine.Presentation;

/// <summary>The size and the number of lines a text is shown with; <see cref="FitLabel"/>'s arithmetic.</summary>
internal readonly record struct TextFit(double Size, int Lines)
{
    /// <summary>The part of the full size a text goes down to before it takes another line, unless told otherwise.</summary>
    public const double SmallestPart = 0.78;

    /// <summary>No text gets smaller than this by itself: the smallest size of iOS's own text styles.</summary>
    public const double SmallestSize = 11;

    /// <summary>How many sizes between the full one and the smallest are tried for more than one line.</summary>
    const int Steps = 12;

    /// <param name="text">The text, as it is drawn.</param>
    /// <param name="roomAcross">The width there is; infinite or 0 when nobody has said.</param>
    /// <param name="roomDown">The height there is, likewise.</param>
    /// <param name="full">The size when there is room.</param>
    /// <param name="smallest">The size below which it takes another line or is cut instead.</param>
    /// <param name="lineHeight">The height of a line at the full size.</param>
    /// <param name="maxLines">The lines it may take.</param>
    /// <param name="alwaysWhole">Never cut and never broken: as small as it has to be.</param>
    /// <param name="width">The width of a part of the text on one line, at the full size.</param>
    public static TextFit Find(string text, double roomAcross, double roomDown, double full, double smallest, double lineHeight, int maxLines, bool alwaysWhole, Func<string, double> width)
    {
        if (roomAcross <= 0 || !double.IsFinite(roomAcross) || full <= 0)
            return new(full, 1);

        var whole = width(text);
        if (whole <= roomAcross)
            return new(full, 1);

        var size = full * roomAcross / whole;
        smallest = Math.Min(full, smallest);
        if (alwaysWhole || size >= smallest)
            return new(size, 1);

        // The size at which this many lines have room above each other.
        double SizeFor(int lines) => roomDown > 0 && double.IsFinite(roomDown) && lineHeight > 0 ? full * roomDown / (lines * lineHeight) : full;
        while (maxLines > 1 && SizeFor(maxLines) < smallest)
            maxLines--;

        // More lines only when no word has to be broken for it: a word in two pieces reads worse than an ellipsis.
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (maxLines <= 1 || words.Length == 0 || words.Max(width) * smallest / full > roomAcross)
            return new(smallest, 1);

        var largest = Math.Min(full, SizeFor(maxLines));
        for (var i = 0; i <= Steps; i++)
        {
            size = largest - (largest - smallest) * i / Steps;
            if (LinesOf(words, roomAcross * full / size, maxLines, width) is var lines && lines <= maxLines)
                return new(size, lines);
        }

        return new(smallest, maxLines);
    }

    /// <summary>The lines the words take when they are broken between words; more than <paramref name="most"/> is said as one more.</summary>
    static int LinesOf(string[] words, double room, int most, Func<string, double> width)
    {
        var lines = 1;
        var line = "";
        foreach (var word in words)
        {
            if (width(word) > room)
                return most + 1;

            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length == 0 || width(longer) <= room)
                line = longer;
            else if (++lines > most)
                return lines;
            else
                line = word;
        }

        return lines;
    }
}
