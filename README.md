# Tokelo Mashiane · Portfolio

My personal portfolio, built with **C# and ASP.NET Core Razor Pages on .NET 10**.

It's a simple site on purpose: warm, quiet colours, readable text and fast pages. It follows your device's light or dark setting. There's also a small terminal you can type commands into, answered by a C# API.

**Live site:** [tokelomashiane.com](https://tokelomashiane.com)

## Features

- **Home page** with an introduction, selected work, about and skills, experience and education, the terminal and contact details.
- **Projects page** with a tech filter (`/projects?tag=Java`) and a write-up page for every project (`/projects/{slug}`).
- **CV page** (`/cv`) built from the same content as the rest of the site, plus a downloadable PDF made from that page.
- **Interactive terminal.** Type `help`. The browser sends each command to `POST /api/terminal` and C# works out the reply.
- **Content in JSON.** No database: two files hold everything the site shows.
- **Fast.** One stylesheet, fonts already on the visitor's device (nothing to download) and two small scripts.
- **Light and dark** colours that follow the visitor's device setting.
- **Works on any screen size**, keyboard friendly, and without animations for people who turn on "reduce motion".
- **SEO basics:** titles, descriptions, canonical links, a social preview image, `/sitemap.xml` and `/robots.txt`.
- **Custom 404 and error pages**, plus security headers.
- **Automated tests** with xUnit.

## Tech stack

| Part | What it uses |
| --- | --- |
| Web framework | ASP.NET Core Razor Pages on .NET 10 (C# 14) |
| Content | JSON files, read with `System.Text.Json` |
| Terminal API | A minimal API endpoint (`app.MapPost`) |
| Front end | Hand-written CSS and plain JavaScript: no frameworks, no web fonts, no build step |
| Tests | xUnit, plus `WebApplicationFactory` to test real pages |
| Hosting | Windows (IIS) .NET hosting at Absolute Hosting, uploaded over FTP |

## Run it on your machine

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check with `dotnet --version`: it should start with 10.

```powershell
dotnet run --project src/Portfolio.Web
```

Then open <http://localhost:5188>. Press Ctrl+C in the terminal to stop it.

While you're working on the site, `dotnet watch` is handier: it picks up changes to C#, Razor pages and CSS while the site keeps running.

```powershell
dotnet watch --project src/Portfolio.Web
```

Prefer an IDE? Open `Portfolio.sln` in Visual Studio 2026 (needed for .NET 10) and press F5, or use VS Code with the C# Dev Kit extension.

## How it fits together

A page request travels like this:

1. **`Program.cs`** starts the app. It registers the services, sets up the middleware (HTTPS, error pages, security headers) and maps the endpoints.
2. A **Razor Page** handles the address. For the home page that's `Pages/Index.cshtml.cs` (the C# "page model") and `Pages/Index.cshtml` (the HTML).
3. The page model gets **`ContentService`** through its constructor. ASP.NET Core hands it over for you: that's dependency injection.
4. `ContentService` read `Data/profile.json` and `Data/projects.json` once, when the app started, and keeps them in memory.
5. The `.cshtml` file turns that data into HTML, inside **`Pages/Shared/_Layout.cshtml`**, which holds the `<head>`, header and footer every page shares.

The terminal works the same way, with JSON instead of HTML: `wwwroot/js/terminal.js` posts what you typed to `/api/terminal`, `TerminalService` works out the reply, and the script prints the lines.

```text
Portfolio/
├── src/Portfolio.Web/              The website
│   ├── Program.cs                  Start-up: services, middleware, endpoints
│   ├── Data/                       Your content (edit these!)
│   │   ├── profile.json
│   │   └── projects.json
│   ├── Models/                     C# classes shaped like the JSON
│   ├── Services/
│   │   ├── ContentService.cs       Loads and checks the JSON
│   │   └── TerminalService.cs      The terminal's commands
│   ├── Pages/                      Razor Pages: .cshtml (HTML) + .cshtml.cs (C#)
│   │   ├── Index.cshtml            The home page
│   │   ├── Cv.cshtml               /cv, also the source of the PDF
│   │   ├── Projects/               /projects and /projects/{slug}
│   │   ├── Shared/                 Layout and reusable pieces (project card, timeline entry)
│   │   ├── Status.cshtml           404 and other error codes
│   │   └── Error.cshtml            Unexpected server errors
│   └── wwwroot/                    Files sent as they are: css, js, images, icons, the CV PDF
├── tests/Portfolio.Web.Tests/      xUnit tests
├── tools/
│   ├── export-cv.ps1               Saves /cv as the downloadable PDF
│   └── make-images.ps1             Draws the icons and the social preview image
├── deploy/app_offline.htm          "Back in a minute" page for FTP updates
├── docs/                           Deployment guide (and the old ring logo, in docs/brand)
└── publish.ps1                     Tests and builds the site into publish/, ready for FTP
```

## Everyday changes

All content lives in `src/Portfolio.Web/Data/`. The JSON files allow `// comments` and trailing commas, so small slips are fine. If a file has a real mistake, the app refuses to start and the error names the file and the line: better than a half-broken site.

The JSON is read once at start-up, so **restart the app after editing it**. With `dotnet watch`, press Ctrl+R in its terminal: it notices JSON edits but doesn't restart by itself.

### Update your details

`Data/profile.json` holds your name, role, headline, availability line, website, bio (`about`), the AI note, social links, skills, what you're `learning`, experience, education and a few CV-only details (`cv`). Change the text and restart.

To add a photo, save a square picture (at least 600 × 600 pixels) as `wwwroot/img/me.jpg` and set `"photo": "img/me.jpg"`. It appears next to your name at the top of the home page.

### Add a project

1. Open `Data/projects.json`.
2. Copy an existing project, from its `{` to its `},`, and paste it where it should appear. The order in the file is the order on the site.
3. Fill in the fields:

   | Field | Required | What it does |
   | --- | --- | --- |
   | `slug` | Yes | The address: `/projects/my-app`. Lowercase letters, numbers and single dashes. Must be unique. |
   | `title` | Yes | The project's name. |
   | `summary` | Yes | One or two sentences for the card. |
   | `description` | | Paragraphs for the project page (a list of strings). |
   | `highlights` | | Bullet points: what you built. |
   | `learned` | | Bullet points: what you learned. |
   | `tech` | | Tags. They also power the filter on `/projects`. |
   | `status` | | `"Live"`, `"InProgress"` or `"Complete"` (the default). |
   | `role` | | For example `"Solo project"` or `"Team project · 6 people"`. |
   | `year` | | For example `2026`. |
   | `featured` | | `true` puts the project on the home page. The first four featured projects also go on the CV. |
   | `image` | | A picture inside `wwwroot`, for example `"img/projects/my-app.jpg"`. |
   | `liveUrl`, `sourceUrl` | | Buttons to the live site and the code. Use full `https://` addresses. |

4. Run `dotnet test`. The tests catch a badly formed or duplicate slug, a missing image file and links that aren't `https://`.
5. Restart the app and open `/projects/your-slug`.

Made a game? Add it the same way, with tags such as `"Unity"`, `"Godot"` or `"C#"`, and point `liveUrl` at its itch.io page.

### Project images

- Make them 1200 × 750 pixels (16:10) and save them as JPG. Aim for under 200 KB; [Squoosh](https://squoosh.app) shrinks images in the browser.
- Put the file in `wwwroot/img/projects/` and set `"image"` to its path.
- No image yet? Leave `image` out: the card shows the project's initials on a plain colour instead.

### Update your CV

The `/cv` page is built from your content:

- the profile paragraph and the "Other" list come from `"cv"` in `profile.json`;
- experience, education and skills come from the rest of `profile.json`;
- the projects are the first four `featured` ones in `projects.json`.

The downloadable PDF is a saved copy of that page. After changing anything on it, make a fresh PDF:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\export-cv.ps1
```

The script starts the site, opens `/cv` in Microsoft Edge without showing a window, saves it as `wwwroot/files/tokelo-mashiane-cv.pdf` (the `cvUrl` in `profile.json`) and stops the site again. Open the PDF to check it, then publish as usual.

The site and its code are public, so keep your ID number, home address and phone numbers off the CV. Your email, website, GitHub and LinkedIn are enough for anyone to reach you.

### Add a terminal command

Commands live in a dictionary in the constructor of `Services/TerminalService.cs`. Add a line:

```csharp
["coffee"] = new("coffee", "brew a fresh cup", _ => Say("Brewing... done. Back to the code.", "accent")),
```

- The key (`"coffee"`) is what visitors type. Upper or lower case doesn't matter.
- The next two values are what `help` shows.
- The lambda (`_ => ...`) runs when someone types the command. The `_` means "ignore the argument". A command that needs one, like `project 2`, takes a `string` instead: see `ShowProject`.
- `Say(text, style)` is a shortcut for a one-line reply. The styles are `"text"`, `"muted"`, `"accent"`, `"heading"` and `"error"`.
- Add `Hidden: true` for an easter egg that `help` doesn't list.

Then add a test to `tests/Portfolio.Web.Tests/TerminalServiceTests.cs`:

```csharp
[Fact]
public void Coffee_brews_a_cup()
{
    var text = AllText(_terminal.Execute("coffee"));

    Assert.Contains("Brewing", text);
}
```

### Change colours and fonts

Section 1 of `wwwroot/css/site.css` ("Design tokens") holds the colours, fonts and sizes as CSS variables:

- The light colours are in `:root`, and the dark ones in the `@media (prefers-color-scheme: dark)` block below it. Change a variable in both places.
- The accent colour is `--accent`: terracotta, `#a5482a` in light mode and `#e0916b` in dark mode.
- The fonts are lists of fonts already on people's devices: `--font-serif` for headings, `--font-sans` for text and `--font-mono` for the terminal. The browser uses the first one it has.

If you change the page colours, also update `theme-color` in `Pages/Shared/_Layout.cshtml`, the colours in `wwwroot/site.webmanifest`, and the colours at the top of `tools/make-images.ps1`.

### Change the terminal banner

The TOKELO in the terminal is plain text inside `<pre class="terminal__banner">` in `Pages/Index.cshtml`. It uses the FIGlet font "ANSI Shadow", and [patorjk.com/software/taag](https://patorjk.com/software/taag/) can make a new one.

### Icons and the social preview image

When someone shares your link on LinkedIn or WhatsApp, those sites show `wwwroot/img/og-image.jpg`: your name, role and website on the site's colours. The tab icon is a terracotta square with a "T".

`tools/make-images.ps1` draws all of them, reading your details from `profile.json`. Run it again after changing your name, role or website:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\make-images.ps1
```

## Tests

```powershell
dotnet test
```

- **`ContentServiceTests`** check the real JSON files: the required fields, valid and unique slugs, image and CV files that exist and `https://` links. They also check that mistakes in the JSON are caught.
- **`TerminalServiceTests`** call `TerminalService.Execute()` directly and check the replies.
- **`SiteTests`** start the whole site in memory with `WebApplicationFactory` and request real pages: every project page loads, the CV page and PDF work, unknown pages get the custom 404, the terminal API answers and the security headers are sent.
- **`CvTests`** check the small helper that shortens web addresses on the CV.

`publish.ps1` runs them before every build, so a broken site never gets uploaded.

## Deploying

The short version:

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

It runs the tests and builds the site into `publish/`. You then upload everything inside that folder over FTP. [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) walks you through the first upload, updates, the domain, HTTPS and fixes for common errors.

## Practice ideas

Each idea is small, fits this codebase and practises something employers ask about. Write a test for each one.

**Starter**

1. **A `tech <name>` command** that lists the projects using a technology, for example `tech java`. Learn: string handling, LINQ. Hint: `ContentService.ProjectsUsing()` already does the filtering.
2. **A `random` command** that shows a random project. Learn: `Random.Shared`, working with lists.
3. **An `/api/projects` endpoint** that returns every project as JSON, with one `app.MapGet(...)` line in `Program.cs`. Learn: minimal APIs, JSON serialisation.

**Intermediate**

4. **Use `website` from `profile.json` for canonical links and the sitemap**, instead of whatever address the visitor typed. Learn: passing settings around, building URLs safely.
5. **Your latest GitHub repos**, fetched from the GitHub API with `HttpClient` and cached for an hour with `IMemoryCache`. Learn: `async`/`await`, `HttpClient`, caching, coping when an API is down.
6. **Tests on every push**, with a GitHub Actions workflow that runs `dotnet test`. Learn: continuous integration, YAML.

**Challenge**

7. **A contact form** with data-annotation validation, the anti-forgery token, rate limiting and email over SMTP. Learn: model binding, validation, keeping passwords out of Git.
8. **A devlog**: posts written as Markdown files and rendered with the Markdig NuGet package. Learn: file I/O, NuGet packages, routing.
9. **Projects in a database**, using SQLite and Entity Framework Core. JSON is simpler and perfectly fine for this site; do it to learn EF Core, migrations and LINQ queries against a database.

## How this was built

I built this site with an AI assistant as my pair programmer. I'm working through every part of it so I understand it and can maintain it myself, and the practice list above is how I'm turning that into real C# skill.

## Credits

The terminal idea was inspired by [Michael Teschner's portfolio](https://www.michaelteschner.com/).
