using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages;

/// <summary>
/// The /cv page: your CV as a web page, built from profile.json and projects.json.
/// </summary>
/// <remarks>
/// This page is also where the downloadable PDF comes from: tools/export-cv.ps1 opens it in
/// a browser and saves it as a PDF. The print styles in site.css (section 17) hide everything
/// except the CV itself. So: edit the JSON, run the script, and the PDF matches the site.
/// </remarks>
public class CvModel(ContentService content) : PageModel
{
    /// <summary>How many featured projects the CV lists. Keep it short: a CV should fit on two pages.</summary>
    public const int ProjectLimit = 4;

    public Profile Profile => content.Profile;

    public IReadOnlyList<Project> Projects { get; private set; } = [];

    public void OnGet()
    {
        Projects = content.FeaturedProjects.Take(ProjectLimit).ToList();
    }

    /// <summary>
    /// Shortens a web address for print: "https://www.github.com/me/" becomes "github.com/me".
    /// </summary>
    public static string ShortUrl(string url)
    {
        var text = url;

        foreach (var prefix in new[] { "https://", "http://", "www." })
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                text = text[prefix.Length..]; // [n..] means "from position n to the end"
            }
        }

        return text.TrimEnd('/');
    }
}
