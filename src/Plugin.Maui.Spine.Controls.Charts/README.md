# Plugin.Maui.Spine.Controls.Charts

Charts for dashboards, drawn with Microsoft.Maui.Graphics, in an app with or without the main package (the package brings
`Plugin.Maui.Spine.Core` and `Plugin.Maui.Spine.Common`, not navigation):

- `LineChart`: a time series as a line over a band, with wall-clock times (summer/winter time marked), gaps, bands
  between two series, thinning and smoothing that never hide a value outside the band, and a live last point.
- `RingChart`: a share (0–1) as a ring, clockwise from 12 o'clock; null draws only the track.
- `BarChart`: a share as a bar.
- `ColumnChart`: values as columns with a label under each, such as cost per day.
- `ChartScroller`: a line or column chart moved along time with two fingers (or one), the history loaded a day at a
  time from the app's `IChartHistory` as the window nears it, with the day or month names following over the plot.

```bash
dotnet add package Plugin.Maui.Spine.Controls.Charts
```

The track is the value's colour mixed towards the background (`ChartColors.Track`), and follows the theme.

## Documentation

- [Charts](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/charts.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
