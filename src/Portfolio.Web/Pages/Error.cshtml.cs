using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portfolio.Web.Pages;

/// <summary>
/// Shown when the site crashes in production (see app.UseExceptionHandler in Program.cs).
/// While developing you'll see the detailed developer error page instead.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)] // never cache an error
[IgnoreAntiforgeryToken] // the crash might have happened during a POST, so don't demand a form token here
public class ErrorModel : PageModel
{
    /// <summary>An id for this request, handy for matching it up with the server logs.</summary>
    public string? RequestId { get; set; }

    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
    }
}
