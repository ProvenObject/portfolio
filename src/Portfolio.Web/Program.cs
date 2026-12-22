// =============================================================================
//  Program.cs: where the website starts.
//
//  This file runs once, top to bottom, when the app starts:
//    1. Register services (classes that pages can ask for)
//    2. Build the app
//    3. Set up the middleware pipeline (every request passes through it, in order)
//    4. Map endpoints (which code answers which URL)
//    5. Run
// =============================================================================

using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Xml.Linq;
using Microsoft.Extensions.WebEncoders;
using Portfolio.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------------------------
// 1. SERVICES (dependency injection)
//    Register a class here, then any page can receive it in its constructor.
// -----------------------------------------------------------------------------

// Razor Pages: the .cshtml files in the /Pages folder.
builder.Services.AddRazorPages();

// Generate lowercase links (/projects instead of /Projects). Looks tidier and is better for SEO.
builder.Services.Configure<RouteOptions>(options => options.LowercaseUrls = true);

// Let Razor write letters like "š" (as in Thušo) as-is instead of "&#x161;".
// Still safe: characters like < > & " are always encoded.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// Our own services. "Singleton" = one shared instance for the whole app.
// ContentService reads Data/profile.json and Data/projects.json right here, at startup.
// If a JSON file has a mistake, the app stops and the error message names the file.
var dataFolder = Path.Combine(builder.Environment.ContentRootPath, "Data");
builder.Services.AddSingleton(new ContentService(dataFolder));
builder.Services.AddSingleton<TerminalService>();

var app = builder.Build();

// -----------------------------------------------------------------------------
// 2. MIDDLEWARE PIPELINE: every request passes through these, top to bottom.
// -----------------------------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    // In production, show the friendly /Error page instead of crash details...
    app.UseExceptionHandler("/Error");
    // ...and tell browsers to only ever use HTTPS for this site (HSTS).
    app.UseHsts();
}

// For "empty" error responses like 404, show our own page instead (Pages/Status.cshtml).
app.UseStatusCodePagesWithReExecute("/status/{0}");

app.UseHttpsRedirection();

// A few security headers. They cost nothing and make browsers stricter with our site.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";       // don't guess file types
    headers.XFrameOptions = "DENY";                // other sites can't show us inside an <iframe>
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

app.UseRouting();

// -----------------------------------------------------------------------------
// 3. ENDPOINTS: what answers each URL.
// -----------------------------------------------------------------------------

app.MapStaticAssets();          // files in wwwroot: css, js, images
app.MapRazorPages()             // the pages in /Pages
   .WithStaticAssets();

// The terminal on the home page POSTs { "input": "help" } here and prints the reply.
// Try it yourself: open Portfolio.Web.http in Visual Studio and click "Send request".
app.MapPost("/api/terminal", (TerminalRequest request, TerminalService terminal) =>
    terminal.Execute(request.Input));

// sitemap.xml tells search engines which pages exist.
// It's built from the JSON files, so new projects and CV versions are included automatically.
app.MapGet("/sitemap.xml", (HttpRequest request, ContentService content) =>
{
    var baseUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";

    var paths = new List<string> { "/", "/projects", "/cv" };
    paths.AddRange(content.Profile.Cv.Versions.Select(version => $"/cv/{version.Slug}"));
    paths.AddRange(content.Projects.Select(project => $"/projects/{project.Slug}"));

    XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
    var sitemap = new XElement(ns + "urlset",
        paths.Select(path => new XElement(ns + "url",
            new XElement(ns + "loc", baseUrl + path))));

    return Results.Text(sitemap.ToString(), "application/xml");
});

// robots.txt lets search engines crawl everything and points them at the sitemap.
app.MapGet("/robots.txt", (HttpRequest request) =>
    Results.Text(
        $"User-agent: *\nAllow: /\n\nSitemap: {request.Scheme}://{request.Host}{request.PathBase}/sitemap.xml\n",
        "text/plain"));

app.Run();

// Lets the test project start the site in memory (WebApplicationFactory<Program>).
public partial class Program { }
