using Portfolio.Web.Services;

namespace Portfolio.Web.Tests;

/// <summary>
/// Tests for the terminal's commands. No web server needed: we just call
/// TerminalService.Execute() directly and check what it returns.
/// </summary>
public class TerminalServiceTests
{
    private readonly TerminalService _terminal = new(TestData.Content);

    /// <summary>All the printed text of a result, joined together, to make "contains" checks easy.</summary>
    private static string AllText(TerminalResult result) => string.Join("\n", result.Lines.Select(line => line.Text));

    [Fact]
    public void Help_lists_the_main_commands()
    {
        var text = AllText(_terminal.Execute("help"));

        Assert.Contains("whoami", text);
        Assert.Contains("projects", text);
        Assert.Contains("contact", text);
    }

    [Fact]
    public void Help_does_not_reveal_hidden_commands()
    {
        var text = AllText(_terminal.Execute("help"));

        Assert.DoesNotContain("sudo", text);
    }

    [Theory]
    [InlineData("HELP")]
    [InlineData("  help  ")]
    [InlineData("Help")]
    public void Commands_ignore_case_and_extra_spaces(string input)
    {
        var result = _terminal.Execute(input);

        Assert.DoesNotContain(result.Lines, line => line.Style == "error");
    }

    [Fact]
    public void Unknown_commands_return_a_friendly_error()
    {
        var result = _terminal.Execute("make-coffee");

        var line = Assert.Single(result.Lines);
        Assert.Equal("error", line.Style);
        Assert.Contains("make-coffee", line.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_input_prints_nothing(string? input)
    {
        Assert.Empty(_terminal.Execute(input).Lines);
    }

    [Fact]
    public void Very_long_input_is_rejected()
    {
        var input = new string('a', TerminalService.MaxInputLength + 1);

        var line = Assert.Single(_terminal.Execute(input).Lines);
        Assert.Equal("error", line.Style);
    }

    [Fact]
    public void Echo_repeats_the_text()
    {
        var line = Assert.Single(_terminal.Execute("echo hello there").Lines);

        Assert.Equal("hello there", line.Text);
    }

    [Fact]
    public void Clear_tells_the_browser_to_clear_the_screen()
    {
        var result = _terminal.Execute("clear");

        Assert.True(result.Clear);
        Assert.Empty(result.Lines);
    }

    [Fact]
    public void Project_by_number_shows_that_project()
    {
        var first = TestData.Content.Projects[0];

        Assert.Contains(first.Title, AllText(_terminal.Execute("project 1")));
    }

    [Fact]
    public void Project_by_name_finds_a_partial_match()
    {
        var pantry = TestData.Content.FindProject("smart-pantry-manager")!;

        Assert.Contains(pantry.Title, AllText(_terminal.Execute("project pantry")));
    }

    [Fact]
    public void Project_with_a_bad_number_returns_an_error()
    {
        var line = Assert.Single(_terminal.Execute("project 999").Lines);

        Assert.Equal("error", line.Style);
    }

    [Fact]
    public void Contact_links_to_the_email_address()
    {
        var result = _terminal.Execute("contact");

        Assert.Contains(result.Lines, line => line.Href == $"mailto:{TestData.Content.Profile.Email}");
    }

    [Fact]
    public void Cv_links_to_the_pdf_and_the_cv_page()
    {
        var cvUrl = TestData.Content.Profile.CvUrl;
        if (cvUrl is null) return; // no CV in profile.json, nothing to check

        var result = _terminal.Execute("cv");

        Assert.Contains(result.Lines, line => line.Href == $"/{cvUrl}");
        Assert.Contains(result.Lines, line => line.Href == "/cv");
    }

    [Fact]
    public void Honest_is_a_hidden_easter_egg()
    {
        var text = AllText(_terminal.Execute("honest"));

        Assert.Contains("honest work", text);
        Assert.DoesNotContain("honest", AllText(_terminal.Execute("help")));
    }
}
