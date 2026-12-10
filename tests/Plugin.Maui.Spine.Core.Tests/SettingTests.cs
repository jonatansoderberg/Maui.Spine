using System.ComponentModel;
using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>A typed setting: its default, what it stores, and what it announces.</summary>
public class SettingTests
{
    private enum Unit { Metric, Imperial }

    [Fact]
    public void Nothing_stored_reads_as_the_default()
    {
        var store = new FakeStore();
        var setting = new Setting<int>("count", 7, store);

        Assert.Equal(7, setting.Value);
        Assert.False(setting.IsSet);
        Assert.Empty(store.Values);
    }

    [Fact]
    public void A_value_is_stored_under_the_key_and_read_back_by_another_instance()
    {
        var store = new FakeStore();
        var setting = new Setting<bool>("clock.seconds", false, store) { Value = true };

        Assert.True(setting.IsSet);
        Assert.Equal(true, store.Values["clock.seconds"]);
        Assert.True(new Setting<bool>("clock.seconds", false, store).Value);
    }

    [Fact]
    public void A_change_is_announced_once_with_the_new_value()
    {
        var setting = new Setting<string>("name", "", new FakeStore());
        var properties = new List<string?>();
        var values = new List<string>();
        setting.PropertyChanged += (_, e) => properties.Add(e.PropertyName);
        setting.ValueChanged += (_, value) => values.Add(value);

        setting.Value = "Ada";
        setting.Value = "Ada";

        Assert.Equal([nameof(Setting<string>.IsSet), nameof(Setting<string>.Value)], properties);
        Assert.Equal(["Ada"], values);
    }

    [Fact]
    public void Storing_the_default_sets_it_without_a_value_change()
    {
        var setting = new Setting<int>("count", 7, new FakeStore());
        var properties = new List<string?>();
        setting.PropertyChanged += (_, e) => properties.Add(e.PropertyName);

        setting.Value = 7;

        Assert.True(setting.IsSet);
        Assert.Equal([nameof(Setting<int>.IsSet)], properties);
    }

    [Fact]
    public void Reset_removes_the_value_and_announces_the_default()
    {
        var store = new FakeStore();
        var setting = new Setting<double>("scale", 1.0, store) { Value = 1.5 };
        var values = new List<double>();
        setting.ValueChanged += (_, value) => values.Add(value);

        setting.Reset();

        Assert.False(setting.IsSet);
        Assert.Empty(store.Values);
        Assert.Equal([1.0], values);
    }

    [Fact]
    public void An_enum_is_stored_by_name_and_an_unknown_name_reads_as_the_default()
    {
        var store = new FakeStore();
        var setting = new Setting<Unit>("unit", Unit.Metric, store) { Value = Unit.Imperial };

        Assert.Equal("Imperial", store.Values["unit"]);
        Assert.Equal(Unit.Imperial, setting.Value);

        store.Values["unit"] = "Nautical";
        Assert.Equal(Unit.Metric, setting.Value);
    }

    [Fact]
    public void A_nullable_value_is_removed_by_null()
    {
        var store = new FakeStore();
        var setting = new Setting<int?>("limit", null, store) { Value = 3 };

        Assert.Equal(3, setting.Value);

        setting.Value = null;

        Assert.Null(setting.Value);
        Assert.False(setting.IsSet);
    }

    [Fact]
    public void A_type_the_preferences_cannot_store_is_refused()
    {
        Assert.Throws<NotSupportedException>(() => new Setting<List<int>>("list", [], new FakeStore()));
        Assert.Throws<NotSupportedException>(() => new Setting<decimal>("price", 0m, new FakeStore()));
    }

    [Fact]
    public void A_key_is_required()
    {
        Assert.Throws<ArgumentException>(() => new Setting<int>("", 0, new FakeStore()));
    }

    private sealed class FakeStore : ISettingStore
    {
        public Dictionary<string, object> Values { get; } = [];

        public bool Contains(string key) => Values.ContainsKey(key);

        public object Get(string key, Type type)
        {
            Assert.IsType(type, Values[key]);
            return Values[key];
        }

        public void Set(string key, object value) => Values[key] = value;

        public void Remove(string key) => Values.Remove(key);
    }
}
