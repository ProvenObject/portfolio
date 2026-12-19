using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages;

/// <summary>
/// The home page's "page model": it collects the data Index.cshtml needs.
/// </summary>
/// <remarks>
/// The bit in brackets after the class name is a "primary constructor".
/// ASP.NET Core sees that this page needs a ContentService and a TerminalService,
/// and hands it the ones registered in Program.cs. That's dependency injection.
/// </remarks>
public class IndexModel(ContentService content, TerminalService terminal) : PageModel
{
    public Profile Profile => content.Profile;

    public IReadOnlyList<Project> FeaturedProjects { get; private set; } = [];

    public int ProjectCount => content.Projects.Count;

    /// <summary>Space-separated command names, used by terminal.js for Tab-completion.</summary>
    public string TerminalCommands { get; private set; } = "";

    /// <summary>Runs when someone visits the page (an HTTP GET request).</summary>
    public void OnGet()
    {
        FeaturedProjects = content.FeaturedProjects.ToList();
        TerminalCommands = string.Join(' ', terminal.CommandNames);
    }
}
