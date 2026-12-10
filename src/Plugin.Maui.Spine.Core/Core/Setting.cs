using System.ComponentModel;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// One stored setting with a type: a key, a default and a <see cref="Value"/> that reads and writes the platform's
/// preferences and tells bindings when it changes. Keep one instance per key (a static field, or a property of a
/// singleton), since an instance only announces the changes made through it.
/// </summary>
/// <remarks>
/// The value is a text, a <see cref="bool"/>, an <see cref="int"/>, a <see cref="long"/>, a <see cref="double"/>, a
/// <see cref="float"/>, a <see cref="DateTime"/> or an enum (stored by name), or the nullable form of one of them.
/// Anything larger belongs in a file or a database, and a secret in <c>SecureStorage</c>.
/// </remarks>
/// <example>
/// <code>
/// public static class AppSettings
/// {
///     public static Setting&lt;bool&gt; ShowSeconds { get; } = new("clock.seconds", false);
/// }
///
/// &lt;SpineRow Title="Seconds" IsToggled="{Binding Value, Source={x:Static local:AppSettings.ShowSeconds}}" /&gt;
/// </code>
/// </example>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class Setting<T> : INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs _valueChanged = new(nameof(Value));
    private static readonly PropertyChangedEventArgs _isSetChanged = new(nameof(IsSet));

    private readonly ISettingStore _store;
    private readonly Type _type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

    internal Setting(string key, T defaultValue, ISettingStore store)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (!_type.IsEnum && Array.IndexOf(SettingTypes.Stored, _type) < 0)
            throw new NotSupportedException($"A Setting<{typeof(T).Name}> cannot be stored in the preferences: use a text, a bool, a number, a DateTime or an enum.");

        Key = key;
        DefaultValue = defaultValue;
        _store = store;
    }

    /// <summary>The key the value is stored under.</summary>
    public string Key { get; }

    /// <summary>The value while nothing is stored.</summary>
    public T DefaultValue { get; }

    /// <summary>Whether a value is stored; false means <see cref="Value"/> is <see cref="DefaultValue"/>.</summary>
    public bool IsSet => _store.Contains(Key);

    /// <summary>
    /// The stored value, or <see cref="DefaultValue"/> while none is. Setting it stores it at once; setting null
    /// (for a nullable type) removes it, as <see cref="Reset"/> does.
    /// </summary>
    public T Value
    {
        get => Read();
        set
        {
            var old = Read();
            var wasSet = IsSet;

            if (value is null)
                _store.Remove(Key);
            else
                _store.Set(Key, _type.IsEnum ? value.ToString()! : value);

            Announce(old, wasSet);
        }
    }

    /// <summary>Raised when <see cref="Value"/> or <see cref="IsSet"/> changes through this instance.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after <see cref="Value"/> changed, with the new value.</summary>
    public event EventHandler<T>? ValueChanged;

    /// <summary>Removes the stored value, so <see cref="Value"/> is <see cref="DefaultValue"/> again.</summary>
    public void Reset()
    {
        var old = Read();
        var wasSet = IsSet;
        _store.Remove(Key);
        Announce(old, wasSet);
    }

    private T Read()
    {
        if (!_store.Contains(Key))
            return DefaultValue;

        // An enum is stored by name; a name that no longer exists reads as the default.
        if (_type.IsEnum)
            return Enum.TryParse(_type, (string)_store.Get(Key, typeof(string)), out var parsed) ? (T)parsed : DefaultValue;

        return (T)_store.Get(Key, _type);
    }

    private void Announce(T old, bool wasSet)
    {
        var now = Read();

        if (IsSet != wasSet)
            PropertyChanged?.Invoke(this, _isSetChanged);

        if (EqualityComparer<T>.Default.Equals(old, now))
            return;

        PropertyChanged?.Invoke(this, _valueChanged);
        ValueChanged?.Invoke(this, now);
    }
}

/// <summary>
/// What a <see cref="Setting{T}"/> stores in: the platform's preferences in an app, a dictionary in a test. The
/// values are of the <see cref="SettingTypes.Stored"/> types, never nullable, and <see cref="Get"/> is asked only
/// for a key the store contains.
/// </summary>
internal interface ISettingStore
{
    bool Contains(string key);

    object Get(string key, Type type);

    void Set(string key, object value);

    void Remove(string key);
}

internal static class SettingTypes
{
    /// <summary>The types the platforms' preferences store as they are.</summary>
    public static readonly Type[] Stored =
        [typeof(string), typeof(bool), typeof(int), typeof(long), typeof(double), typeof(float), typeof(DateTime)];
}
