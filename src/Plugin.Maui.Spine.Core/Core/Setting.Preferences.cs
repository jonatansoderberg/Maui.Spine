namespace Plugin.Maui.Spine.Core;

public sealed partial class Setting<T>
{
    /// <summary>A setting stored in the platform's preferences.</summary>
    /// <param name="key">The key the value is stored under.</param>
    /// <param name="defaultValue">The value while nothing is stored.</param>
    /// <param name="preferences">The preferences to store in; <see cref="Preferences.Default"/> when null. A test passes its own.</param>
    public Setting(string key, T defaultValue, IPreferences? preferences = null)
        : this(key, defaultValue, new PreferencesStore(preferences))
    {
    }

    // Preferences.Default is asked for at each use, not held, so a setting made in a static initializer does not touch
    // the platform before the app has started.
    private sealed class PreferencesStore(IPreferences? preferences) : ISettingStore
    {
        private IPreferences Store => preferences ?? Preferences.Default;

        public bool Contains(string key) => Store.ContainsKey(key);

        // The preferences take and give the stored types themselves: a nullable or a boxed value is refused.
        public object Get(string key, Type type) =>
            type == typeof(string) ? Store.Get(key, "")
            : type == typeof(bool) ? Store.Get(key, false)
            : type == typeof(int) ? Store.Get(key, 0)
            : type == typeof(long) ? Store.Get(key, 0L)
            : type == typeof(double) ? Store.Get(key, 0d)
            : type == typeof(float) ? Store.Get(key, 0f)
            : Store.Get(key, default(DateTime));

        public void Set(string key, object value)
        {
            switch (value)
            {
                case string text: Store.Set(key, text); break;
                case bool flag: Store.Set(key, flag); break;
                case int number: Store.Set(key, number); break;
                case long number: Store.Set(key, number); break;
                case double number: Store.Set(key, number); break;
                case float number: Store.Set(key, number); break;
                case DateTime date: Store.Set(key, date); break;
            }
        }

        public void Remove(string key) => Store.Remove(key);
    }
}
