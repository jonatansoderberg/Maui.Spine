using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>
/// The listings of <c>docs/wiki/reference-app.md</c> are the files they name. Run with <c>SPINE_UPDATE_DOCS=1</c> to
/// rewrite them from the files.
/// </summary>
public partial class ReferenceAppDocsTests
{
    private const string Page = "docs/wiki/reference-app.md";

    private static readonly string Root = FindRoot();

    [Fact]
    public void Every_listing_is_its_file()
    {
        var path = Path.Combine(Root, Page);
        var current = File.ReadAllText(path).ReplaceLineEndings("\n");

        var expected = Listing().Replace(current, match =>
        {
            var (file, tabs) = (match.Groups["file"].Value, match.Groups["tabs"].Success);
            var text = Resolve(File.ReadAllText(Path.Combine(Root, file)).ReplaceLineEndings("\n"), tabs);
            return $"<!-- file: {file}{(tabs ? " (tabs)" : "")} -->\n```{Language(file)}\n{text.TrimEnd('\n')}\n```\n<!-- /file -->";
        });

        if (Environment.GetEnvironmentVariable("SPINE_UPDATE_DOCS") == "1")
            File.WriteAllText(path, expected);
        else
            Assert.True(expected == current,
                $"{Page} differs from the files it lists. Run the test with SPINE_UPDATE_DOCS=1 to rewrite it.");
    }

    [Fact]
    public void Every_reference_page_file_is_listed()
    {
        var page = File.ReadAllText(Path.Combine(Root, Page));
        var pages = Path.Combine(Root, "templates", "spine-app", "Pages");

        var missing = Directory.EnumerateFiles(pages, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Root, file).Replace('\\', '/'))
            .Where(file => !page.Contains($"<!-- file: {file} -->", StringComparison.Ordinal))
            .ToList();

        Assert.True(missing.Count == 0, $"{Page} does not list {string.Join(", ", missing)}");
    }

    [Theory]
    [InlineData(false, "a\nregion\nz\n")]
    [InlineData(true, "a\ntab\nz\n")]
    public void A_listing_shows_one_form_of_a_file_that_holds_two(bool tabs, string expected) =>
        Assert.Equal(expected, Resolve("a\n#if (Tabs)\ntab\n#else\nregion\n#endif\nz\n", tabs));

    [Fact]
    public void A_block_for_no_tabs_is_left_out_with_tabs() =>
        Assert.Equal("a\nz\n", Resolve("a\n#if (!Tabs)\nsettings\n#endif\nz\n", tabs: true));

    /// <summary>What the template engine makes of the <c>#if (Tabs)</c> blocks, with or without tabs.</summary>
    private static string Resolve(string source, bool tabs)
    {
        var result = new StringBuilder();
        bool? shown = null;

        foreach (var line in source.Split('\n'))
        {
            switch (line.Trim())
            {
                case "#if (Tabs)": shown = tabs; break;
                case "#if (!Tabs)": shown = !tabs; break;
                case "#else" when shown is not null: shown = !shown; break;
                case "#endif" when shown is not null: shown = null; break;
                default:
                    if (shown is null or true)
                        result.Append(line).Append('\n');
                    break;
            }
        }

        // The split leaves one empty piece after the last line break.
        return result.ToString(0, result.Length - 1);
    }

    private static string Language(string file) => Path.GetExtension(file) switch
    {
        ".cs" => "csharp",
        _ => "xml",
    };

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Spine.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Spine.slnx was not found above the test's folder.");
    }

    [GeneratedRegex(@"<!-- file: (?<file>[^ ]+)(?<tabs> \(tabs\))? -->\n(?:.*?\n)??<!-- /file -->", RegexOptions.Singleline)]
    private static partial Regex Listing();
}
