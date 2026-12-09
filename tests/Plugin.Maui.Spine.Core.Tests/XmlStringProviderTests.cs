using System.Globalization;
using System.Text;
using Plugin.Maui.Spine.Common;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

public class XmlStringProviderTests
{
    private static Func<Stream> Document(string xml) => () => new MemoryStream(Encoding.UTF8.GetBytes(xml));

    [Fact]
    public void Two_documents_of_one_culture_are_read_as_one()
    {
        var provider = new XmlStringProvider()
            .Add("", Document("""<strings><s key="Home.Title">Home</s><s key="Common.Save">Save</s></strings>"""))
            .Add("", Document("""<strings><s key="Notes.Title">Notes</s></strings>"""));

        var strings = provider.Load(CultureInfo.InvariantCulture)!;

        Assert.Equal("Home", strings["Home.Title"]);
        Assert.Equal("Save", strings["Common.Save"]);
        Assert.Equal("Notes", strings["Notes.Title"]);
    }

    [Fact]
    public void A_key_in_two_documents_has_the_text_of_the_one_added_last()
    {
        var provider = new XmlStringProvider()
            .Add("sv", Document("""<strings culture="sv"><s key="Common.Save">Spara</s></strings>"""))
            .Add("sv", Document("""<strings culture="sv"><s key="Common.Save">Lagra</s></strings>"""));

        Assert.Equal("Lagra", provider.Load(CultureInfo.GetCultureInfo("sv"))!["Common.Save"]);
    }

    [Fact]
    public void A_culture_without_a_document_gives_nothing()
    {
        var provider = new XmlStringProvider().Add("", Document("<strings />"));

        Assert.Null(provider.Load(CultureInfo.GetCultureInfo("sv")));
    }
}
