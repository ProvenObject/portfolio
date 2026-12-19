using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages.Projects;

/// <summary>
/// The /projects page: every project, with an optional filter by technology,
/// e.g. /projects?tag=C%23 shows only C# projects (%23 is how "#" is written in a URL).
/// </summary>
public class IndexModel(ContentService content) : PageModel
{
    /// <summary>
    /// Filled automatically from the URL's ?tag=... part.
    /// SupportsGet = true is needed because, by default, only form posts fill properties.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? Tag { get; set; }

    public Profile Profile => content.Profile;

    public IReadOnlyList<string> AllTech { get; private set; } = [];

    public IReadOnlyList<Project> Projects { get; private set; } = [];

    public void OnGet()
    {
        AllTech = content.AllTech();
        Projects = content.ProjectsUsing(Tag).ToList();
    }

    /// <summary>True if this tag is the one currently being filtered on.</summary>
    public bool IsSelected(string tech) => string.Equals(tech, Tag, StringComparison.OrdinalIgnoreCase);
}
