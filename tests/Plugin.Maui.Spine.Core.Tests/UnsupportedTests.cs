using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

public class UnsupportedTests
{
    static List<string> Capture(Action act)
    {
        var lines = new List<string>();
        var before = Unsupported.Write;
        Unsupported.Write = lines.Add;
        try
        {
            act();
        }
        finally
        {
            Unsupported.Write = before;
        }

        return lines;
    }

    [Fact]
    public void A_feature_is_said_once_however_many_elements_ask()
    {
        var lines = Capture(() =>
        {
            Assert.True(Unsupported.Say("Test.Once", "it needs another platform."));
            for (var element = 0; element < 100; element++)
                Assert.False(Unsupported.Say("Test.Once", "it needs another platform."));
        });

        Assert.Equal(["[Spine] Test.Once does nothing on this platform: it needs another platform."], lines);
    }

    [Fact]
    public void Each_feature_gets_its_own_line()
    {
        var lines = Capture(() =>
        {
            Unsupported.Say("Test.First", "one.");
            Unsupported.Say("Test.Second", "two.");
            Unsupported.Say("Test.First", "one.");
        });

        Assert.Equal(2, lines.Count);
        Assert.Contains("Test.First", lines[0]);
        Assert.Contains("Test.Second", lines[1]);
    }

    [Fact]
    public void Elements_on_many_threads_still_get_one_line()
    {
        var lines = new List<string>();
        var before = Unsupported.Write;
        Unsupported.Write = line => { lock (lines) lines.Add(line); };
        try
        {
            Parallel.For(0, 200, _ => Unsupported.Say("Test.Threads", "three."));
        }
        finally
        {
            Unsupported.Write = before;
        }

        Assert.Single(lines);
    }
}
