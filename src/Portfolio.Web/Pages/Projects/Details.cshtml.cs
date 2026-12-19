using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages.Projects;

/// <summary>
/// One project's page, e.g. /projects/tetris.
/// The "{slug}" part of the URL (see the @page line in Details.cshtml) arrives as the slug parameter of OnGet.
/// </summary>
public class DetailsModel(ContentService content) : PageModel
{
    // "= null!" tells the compiler "trust me, this gets set before it's used" (it's set in OnGet).
    public Project Project { get; private set; } = null!;

    public Project? Previous { get; private set; }
    public Project? Next { get; private set; }

    /// <summary>
    /// Returns IActionResult (not void) because there are two possible outcomes:
    /// show the page, or send a 404 "not found" if the slug doesn't exist.
    /// </summary>
    public IActionResult OnGet(string slug)
    {
        var project = content.FindProject(slug);
        if (project is null)
        {
            return NotFound(); // Program.cs turns this into our "Page not found" page.
        }

        Project = project;

        // Number starts at 1, list positions start at 0, hence the -1.
        var index = project.Number - 1;
        Previous = index > 0 ? content.Projects[index - 1] : null;
        Next = index < content.Projects.Count - 1 ? content.Projects[index + 1] : null;

        return Page();
    }
}
