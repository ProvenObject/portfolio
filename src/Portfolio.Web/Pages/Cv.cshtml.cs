using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages;

/// <summary>
/// The /cv page: your CV as a web page, built from profile.json and projects.json.
/// </summary>
/// <remarks>
/// This page is also where the downloadable PDFs come from: tools/export-cv.ps1 opens it in
/// a browser and saves it as a PDF. The print styles in site.css (section 17) hide everything
/// except the CV itself. So: edit the JSON, run the script, and the PDFs match the site.
///
/// The CV can have other versions for other kinds of jobs ("versions" in profile.json).
/// /cv shows the main one and /cv/it-support the version with the slug "it-support".
/// </remarks>
public class CvModel(ContentService content) : PageModel
{
    /// <summary>How many featured projects the CV lists. Keep it short: a CV should fit on two pages.</summary>
    public const int ProjectLimit = 4;

    public Profile Profile => content.Profile;

    public IReadOnlyList<Project> Projects { get; private set; } = [];

    /// <summary>The version being shown, or null for the main CV.</summary>
    public CvVersion? Version { get; private set; }

    /// <summary>The skill groups, in the order this version wants them.</summary>
    public IReadOnlyList<SkillGroup> Skills { get; private set; } = [];

    // The parts that change between versions. "??" means "if the left side is null, use the right side",
    // so the main CV (Version is null) uses the values from profile.json as they are.
    public string Role => Version?.Role ?? Profile.Role;
    public string Summary => Version?.Summary ?? Profile.Cv.Summary;
    public string? PdfUrl => Version is null ? Profile.CvUrl : Version.PdfUrl;

    /// <summary>
    /// "version" comes from the address (see the @page line in Cv.cshtml):
    /// /cv/it-support gives "it-support", and plain /cv gives null.
    /// </summary>
    public IActionResult OnGet(string? version)
    {
        if (version is not null)
        {
            Version = Profile.Cv.Versions.FirstOrDefault(
                item => string.Equals(item.Slug, version, StringComparison.OrdinalIgnoreCase));

            if (Version is null)
            {
                return NotFound(); // no version with that slug: Program.cs shows the "Page not found" page
            }
        }

        Projects = content.FeaturedProjects.Take(ProjectLimit).ToList();
        Skills = OrderSkills(Profile.Skills, Version?.SkillsFirst ?? []);
        return Page();
    }

    /// <summary>
    /// Puts the skill groups named in <paramref name="first"/> at the front, in that order.
    /// The other groups keep their order from profile.json.
    /// </summary>
    public static IReadOnlyList<SkillGroup> OrderSkills(IEnumerable<SkillGroup> skills, IList<string> first)
    {
        // Each group gets a position: its place in "first", or a big number if it isn't there.
        // OrderBy keeps groups with the same position in their old order (it's "stable").
        return skills
            .OrderBy(group => first.Contains(group.Title) ? first.IndexOf(group.Title) : int.MaxValue)
            .ToList();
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
