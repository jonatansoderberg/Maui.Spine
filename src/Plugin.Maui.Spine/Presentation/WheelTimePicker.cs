namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// A time picker whose wheels are in the page, as in iOS's Clock when it adds an alarm, instead of a field that opens
/// them in a second sheet. <c>UIDatePicker</c> with wheels on iOS and Mac Catalyst; MAUI's own <see cref="TimePicker"/>
/// elsewhere, so the same markup works on every platform.
/// </summary>
/// <remarks>
/// <see cref="TimePicker.Time"/> binds as on a <see cref="TimePicker"/>. On Apple the wheels follow the user's clock
/// (12 or 24 hours), unless <see cref="TimePicker.Format"/> asks for one: an <c>H</c> in it for 24 hours ("HH:mm"),
/// an <c>h</c> for 12. The fonts and colours of a <see cref="TimePicker"/> apply only where MAUI draws it.
/// </remarks>
/// <example>
/// <code>
/// &lt;WheelTimePicker Time="{Binding Time}" Format="HH:mm" HorizontalOptions="Center" /&gt;
/// </code>
/// </example>
public sealed class WheelTimePicker : TimePicker;
