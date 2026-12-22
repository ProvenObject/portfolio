using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Tests;

/// <summary>
/// Checks that Data/profile.json and Data/projects.json are valid, and that
/// ContentService handles them correctly. Run these after every content change:
/// they catch typos, duplicate slugs and missing images before your visitors do.
/// </summary>
public class ContentServiceTests
{
    private readonly ContentService _content = TestData.Content;

    // ---------------------------------------------------------------- The real content files

    [Fact]
    public void Profile_has_the_basics()
    {
        var profile = _content.Profile;

        Assert.False(string.IsNullOrWhiteSpace(profile.Name));
        Assert.Contains("@", profile.Email);
        Assert.StartsWith(profile.FirstName, profile.Name);
    }

    [Fact]
    public void Projects_are_loaded_and_numbered_in_file_order()
    {
        Assert.NotEmpty(_content.Projects);

        for (var i = 0; i < _content.Projects.Count; i++)
        {
            Assert.Equal(i + 1, _content.Projects[i].Number);
        }
    }

    [Fact]
    public void At_least_one_project_is_featured_on_the_home_page()
    {
        Assert.Contains(_content.Projects, project => project.Featured);
    }

    [Fact]
    public void Every_project_lists_its_tech()
    {
        Assert.All(_content.Projects, project => Assert.NotEmpty(project.Tech));
    }

    [Fact]
    public void Every_project_image_exists_in_wwwroot()
    {
        foreach (var project in _content.Projects.Where(p => p.Image is not null))
        {
            var path = Path.Combine(TestData.WwwRootFolder, project.Image!);
            Assert.True(File.Exists(path), $"'{project.Slug}' points to an image that doesn't exist: wwwroot/{project.Image}");
        }
    }

    [Fact]
    public void The_cv_and_photo_exist_in_wwwroot()
    {
        var profile = _content.Profile;

        // All are optional, so only check the ones profile.json mentions.
        var files = new[] { profile.CvUrl, profile.Photo }.Concat(profile.Cv.Versions.Select(version => version.PdfUrl));

        foreach (var file in files.OfType<string>())
        {
            Assert.True(File.Exists(Path.Combine(TestData.WwwRootFolder, file)), $"profile.json points to a file that doesn't exist: wwwroot/{file}");
        }
    }

    [Fact]
    public void Every_link_is_a_full_https_address()
    {
        var profile = _content.Profile;
        var urls = _content.Projects.SelectMany(p => new[] { p.LiveUrl, p.SourceUrl })
                           .Concat(profile.Socials.Select(s => s.Url))
                           .Concat(profile.Experience.Concat(profile.Education).Select(entry => entry.Url))
                           .Append(profile.Website)
                           .OfType<string>(); // skips the nulls

        Assert.All(urls, url => Assert.StartsWith("https://", url));
    }

    // ---------------------------------------------------------------- ContentService behaviour

    [Fact]
    public void FindProject_ignores_upper_and_lower_case()
    {
        var first = _content.Projects[0];

        Assert.Same(first, _content.FindProject(first.Slug.ToUpperInvariant()));
        Assert.Null(_content.FindProject("no-such-project"));
    }

    [Fact]
    public void ProjectsUsing_filters_by_tech_and_returns_everything_without_a_filter()
    {
        var csharpProjects = _content.ProjectsUsing("c#").ToList();

        Assert.NotEmpty(csharpProjects);
        Assert.All(csharpProjects, p => Assert.Contains("C#", p.Tech));
        Assert.Equal(_content.Projects.Count, _content.ProjectsUsing(null).Count());
    }

    [Fact]
    public void AllTech_has_no_duplicates()
    {
        var tech = _content.AllTech();

        Assert.Equal(tech.Count, tech.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [InlineData("Smart Pantry Manager", "SP")]
    [InlineData("Tetris in Java Swing", "TJ")]
    [InlineData("Grade Calculator", "GC")]
    public void Initials_skip_small_words(string title, string expected)
    {
        var project = new Project { Slug = "x", Title = title, Summary = "x" };

        Assert.Equal(expected, project.Initials);
    }

    // ---------------------------------------------------------------- Bad content is rejected

    [Fact]
    public void Duplicate_slugs_are_rejected()
    {
        var folder = CreateDataFolder("""
            [
              { "slug": "same", "title": "One", "summary": "First" },
              { "slug": "same", "title": "Two", "summary": "Second" }
            ]
            """);

        var error = Assert.Throws<InvalidDataException>(() => new ContentService(folder));
        Assert.Contains("same", error.Message);
    }

    [Theory]
    [InlineData("Has Spaces")]
    [InlineData("UPPERCASE")]
    [InlineData("-starts-with-dash")]
    [InlineData("double--dash")]
    public void Invalid_slugs_are_rejected(string slug)
    {
        var folder = CreateDataFolder($$"""[ { "slug": "{{slug}}", "title": "T", "summary": "S" } ]""");

        Assert.Throws<InvalidDataException>(() => new ContentService(folder));
    }

    [Fact]
    public void A_missing_required_field_gives_an_error_that_names_the_file()
    {
        var folder = CreateDataFolder("""[ { "slug": "no-title", "summary": "Forgot the title" } ]""");

        var error = Assert.Throws<InvalidDataException>(() => new ContentService(folder));
        Assert.Contains("projects.json", error.Message);
    }

    [Theory]
    [InlineData("""[ { "slug": "IT Support", "label": "IT", "role": "R", "summary": "S" } ]""")]
    [InlineData("""[ { "slug": "it", "label": "A", "role": "R", "summary": "S" }, { "slug": "it", "label": "B", "role": "R", "summary": "S" } ]""")]
    public void Cv_versions_with_bad_or_duplicate_slugs_are_rejected(string versionsJson)
    {
        var profileJson = $$"""
            { "name": "A B", "firstName": "A", "role": "R", "headline": "H", "email": "a@b.c",
              "cv": { "versions": {{versionsJson}} } }
            """;
        var folder = CreateDataFolder("[]", profileJson);

        var error = Assert.Throws<InvalidDataException>(() => new ContentService(folder));
        Assert.Contains("profile.json", error.Message);
    }

    /// <summary>
    /// Makes a temporary Data folder with the projects.json we give it, and either
    /// the real profile.json or one we give it.
    /// </summary>
    private static string CreateDataFolder(string projectsJson, string? profileJson = null)
    {
        var folder = Path.Combine(Path.GetTempPath(), "portfolio-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        if (profileJson is null)
        {
            File.Copy(Path.Combine(TestData.DataFolder, "profile.json"), Path.Combine(folder, "profile.json"));
        }
        else
        {
            File.WriteAllText(Path.Combine(folder, "profile.json"), profileJson);
        }

        File.WriteAllText(Path.Combine(folder, "projects.json"), projectsJson);

        return folder;
    }
}
