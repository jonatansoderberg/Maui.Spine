using System.Globalization;
using Plugin.Maui.Spine.Common;
using Xunit;

namespace Plugin.Maui.Spine.Purchases.Tests;

public class StoreOfferTextTests
{
    private enum Products { Yearly, Lifetime }

    public StoreOfferTextTests() => SpineStrings.Current.Culture = CultureInfo.GetCultureInfo("en");

    private static StoreProductInfo Subscription(StorePeriod period, StorePeriod? trial = null) =>
        new(Products.Yearly, ProductKind.Subscription, "Plus", "99 kr", 99m, "SEK", period, trial);

    [Fact]
    public void A_period_is_written_in_words()
    {
        Assert.Equal("1 year", StorePeriod.Year.Text);
        Assert.Equal("7 days", new StorePeriod(7, StorePeriodUnit.Day).Text);
    }

    [Fact]
    public void A_subscription_price_names_its_period()
    {
        Assert.Equal("99 kr/year", Subscription(StorePeriod.Year).PriceText);
        Assert.Equal("99 kr/month", Subscription(StorePeriod.Month).PriceText);
    }

    [Fact]
    public void A_period_of_several_units_is_written_out()
    {
        Assert.Equal("99 kr every 3 months", Subscription(new StorePeriod(3, StorePeriodUnit.Month)).PriceText);
    }

    [Fact]
    public void A_one_time_product_has_its_price_alone()
    {
        var info = new StoreProductInfo(Products.Lifetime, ProductKind.OneTime, "Lifetime", "299 kr", 299m, "SEK");

        Assert.Equal("299 kr", info.PriceText);
        Assert.Null(info.FreeTrialText);
    }

    [Fact]
    public void A_free_trial_is_written_as_the_paywall_writes_it()
    {
        Assert.Equal("7 days free", Subscription(StorePeriod.Year, new StorePeriod(7, StorePeriodUnit.Day)).FreeTrialText);
        Assert.Equal("1 month free", Subscription(StorePeriod.Year, StorePeriod.Month).FreeTrialText);
    }

    [Fact]
    public void The_words_follow_the_app_language()
    {
        SpineStrings.Current.Culture = CultureInfo.GetCultureInfo("sv");

        Assert.Equal("7 dagar gratis", Subscription(StorePeriod.Year, new StorePeriod(7, StorePeriodUnit.Day)).FreeTrialText);
    }

    [Fact]
    public void No_trial_has_no_text()
    {
        Assert.Null(Subscription(StorePeriod.Year).FreeTrialText);
    }
}
