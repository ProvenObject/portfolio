using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc.Testing;
using Portfolio.Web.Services;

namespace Portfolio.Web.Tests;

/// <summary>
/// "Integration tests": they start the whole website in memory and make real HTTP
/// requests to it, like a browser would. If a Razor page has a mistake, these fail.
/// </summary>
/// <remarks>
/// IClassFixture means xUnit creates ONE WebApplicationFactory (one copy of the site)
/// and shares it between all the tests in this class, which keeps them fast.
/// </remarks>
public class SiteTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Razor writes "&" as "&amp;" and so on, so we encode titles the same way before searching the HTML.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    [Theory]
    [InlineData("/")]
    [InlineData("/projects")]
    [InlineData("/projects?tag=C%23")]
    [InlineData("/cv")]
    [InlineData("/sitemap.xml")]
    [InlineData("/robots.txt")]
    [InlineData("/css/site.css")]
    [InlineData("/js/site.js")]
    [InlineData("/js/terminal.js")]
    [InlineData("/favicon.ico")]
    [InlineData("/img/og-image.jpg")]
    public async Task Page_loads(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Home_page_shows_the_name_and_featured_projects()
    {
        var html = await _client.GetStringAsync("/");

        Assert.Contains(TestData.Content.Profile.FirstName, html);
        foreach (var project in TestData.Content.FeaturedProjects)
        {
            Assert.Contains(Html.Encode(project.Title), html);
        }
    }

    [Fact]
    public async Task Every_project_has_a_working_page()
    {
        foreach (var project in TestData.Content.Projects)
        {
            var response = await _client.GetAsync($"/projects/{project.Slug}");
            var html = await response.Content.ReadAsStringAsync();

            Assert.True(response.StatusCode == HttpStatusCode.OK, $"/projects/{project.Slug} returned {response.StatusCode}");
            Assert.Contains(Html.Encode(project.Title), html);
        }
    }

    [Theory]
    [InlineData("/projects/no-such-project")]
    [InlineData("/cv/no-such-version")]
    [InlineData("/definitely-not-a-page")]
    public async Task Unknown_pages_return_404_with_the_custom_page(string url)
    {
        var response = await _client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
    }

    [Fact]
    public async Task Cv_page_shows_the_name_email_and_experience()
    {
        var profile = TestData.Content.Profile;
        var html = await _client.GetStringAsync("/cv");

        Assert.Contains(Html.Encode(profile.Name), html);
        Assert.Contains(profile.Email, html);
        Assert.All(profile.Experience, job => Assert.Contains(Html.Encode(job.Title), html));
    }

    [Fact]
    public async Task Every_cv_version_has_its_own_page_with_its_role_and_summary()
    {
        foreach (var version in TestData.Content.Profile.Cv.Versions)
        {
            var response = await _client.GetAsync($"/cv/{version.Slug}");
            var html = await response.Content.ReadAsStringAsync();

            Assert.True(response.StatusCode == HttpStatusCode.OK, $"/cv/{version.Slug} returned {response.StatusCode}");
            Assert.Contains(Html.Encode(version.Role), html);
            Assert.Contains(Html.Encode(version.Summary), html);
        }
    }

    [Fact]
    public async Task The_header_cv_link_always_goes_to_the_main_cv()
    {
        // On /cv/it-support, ASP.NET would happily reuse "it-support" in the header's link
        // unless _Layout.cshtml says otherwise. This makes sure it doesn't.
        foreach (var version in TestData.Content.Profile.Cv.Versions)
        {
            var html = await _client.GetStringAsync($"/cv/{version.Slug}");

            Assert.Contains("class=\"site-nav__cv\" href=\"/cv\"", html);
        }
    }

    [Fact]
    public async Task Cv_pdfs_can_be_downloaded()
    {
        var profile = TestData.Content.Profile;

        // The main CV and every version that has a PDF (both are optional in profile.json)
        var pdfs = profile.Cv.Versions.Select(version => version.PdfUrl).Prepend(profile.CvUrl).OfType<string>();

        foreach (var pdf in pdfs)
        {
            var response = await _client.GetAsync($"/{pdf}");

            Assert.True(response.StatusCode == HttpStatusCode.OK, $"/{pdf} returned {response.StatusCode}");
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task Terminal_api_answers_commands()
    {
        var response = await _client.PostAsJsonAsync("/api/terminal", new TerminalRequest("whoami"));
        var result = await response.Content.ReadFromJsonAsync<TerminalResult>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.Contains(result.Lines, line => line.Text.Contains(TestData.Content.Profile.Name));
    }

    [Fact]
    public async Task Sitemap_lists_the_cv_and_every_project()
    {
        var xml = await _client.GetStringAsync("/sitemap.xml");

        Assert.Contains("/cv</loc>", xml);
        foreach (var project in TestData.Content.Projects)
        {
            Assert.Contains($"/projects/{project.Slug}", xml);
        }
    }

    [Fact]
    public async Task Security_headers_are_sent()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }
}
