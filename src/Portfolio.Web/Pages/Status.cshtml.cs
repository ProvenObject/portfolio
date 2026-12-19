using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portfolio.Web.Pages;

/// <summary>
/// The page for error codes like 404 (page not found).
/// Program.cs sends empty error responses here with app.UseStatusCodePagesWithReExecute("/status/{0}"),
/// where {0} becomes the code, e.g. /status/404.
/// </summary>
[IgnoreAntiforgeryToken] // the original request might have been a POST
public class StatusModel : PageModel
{
    /// <summary>The status code, taken from the {code} part of the URL.</summary>
    [BindProperty(SupportsGet = true)]
    public int Code { get; set; }

    public bool IsNotFound => Code == 404;

    public void OnGet()
    {
        // If someone opens /status/404 directly, the response would be "200 OK".
        // Send the real code instead, so search engines don't index this page.
        if (Code is >= 400 and <= 599 && Response.StatusCode == StatusCodes.Status200OK)
        {
            Response.StatusCode = Code;
        }
    }
}
