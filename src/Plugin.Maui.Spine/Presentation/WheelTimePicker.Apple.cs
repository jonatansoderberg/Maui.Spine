#if IOS || MACCATALYST
using Foundation;
using Microsoft.Maui.Handlers;
using UIKit;

namespace Plugin.Maui.Spine.Presentation;

internal sealed class WheelTimePickerHandler() : ViewHandler<WheelTimePicker, UIDatePicker>(Mapper)
{
    public static readonly IPropertyMapper<WheelTimePicker, WheelTimePickerHandler> Mapper = new PropertyMapper<WheelTimePicker, WheelTimePickerHandler>(ViewMapper)
    {
        [nameof(TimePicker.Time)] = static (handler, view) => handler.ShowTime(view.Time ?? TimeSpan.Zero),
        [nameof(TimePicker.Format)] = static (handler, view) => handler.PlatformView.Locale = LocaleFor(view.Format),
    };

    protected override UIDatePicker CreatePlatformView() => new()
    {
        Mode = UIDatePickerMode.Time,
        PreferredDatePickerStyle = UIDatePickerStyle.Wheels,
        TimeZone = NSTimeZone.LocalTimeZone,
    };

    protected override void ConnectHandler(UIDatePicker platformView)
    {
        base.ConnectHandler(platformView);
        platformView.ValueChanged += OnValueChanged;
    }

    protected override void DisconnectHandler(UIDatePicker platformView)
    {
        platformView.ValueChanged -= OnValueChanged;
        base.DisconnectHandler(platformView);
    }

    // UIDatePicker has no 12/24-hour switch: the locale decides. One that uses the clock the format asks for, and the
    // user's own when it already does (or the format does not say).
    static NSLocale LocaleFor(string? format)
    {
        var current = NSLocale.CurrentLocale;
        if (string.IsNullOrEmpty(format) || (!format.Contains('H') && !format.Contains('h')))
            return current;

        var userHas12 = NSDateFormatter.GetDateFormatFromTemplate("j", 0, current)?.Contains('a') == true;
        var wants12 = format.Contains('h');
        return userHas12 == wants12 ? current : new NSLocale(wants12 ? "en_US" : "en_GB");
    }

    void ShowTime(TimeSpan time)
    {
        var date = DateTime.SpecifyKind(DateTime.Today + time, DateTimeKind.Local);
        PlatformView.SetDate((NSDate)date, false);
    }

    void OnValueChanged(object? sender, EventArgs e)
    {
        var local = ((DateTime)PlatformView.Date).ToLocalTime();
        var time = new TimeSpan(local.Hour, local.Minute, 0);
        if (VirtualView.Time != time)
            VirtualView.Time = time;
    }
}
#endif
