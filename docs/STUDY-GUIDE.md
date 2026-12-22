# Study guide

This guide takes you through the code of this site one part at a time, so you can change it with confidence and use it to practise C#. After that come two projects to build yourself: a personal page, and a "now playing" card that uses the Spotify API.

New to all of this? Read [How this site works](how-this-site-works.pdf) first. It explains the whole site from the ground up, for complete beginners, with questions to check yourself and step-by-step recipes. This guide then goes further, with more exercises and the two projects.

## How to use this guide

- **Read it in order the first time.** Parts 1 to 8 explain the site. Parts 9 and 10 are projects.
- **Keep the site running while you read**, so you can change something, save and look:

  ```powershell
  dotnet watch --project src/Portfolio.Web
  ```

  Then open <http://localhost:5188>. Razor, C# and CSS changes show up by themselves. JSON changes need a restart: press Ctrl+R in the `dotnet watch` window.
- **Do the "Try this" exercises on a practice branch**, so you can throw them away afterwards:

  ```powershell
  git switch -c practice
  ```

  `git switch -` takes you back to the branch you were on.
- **Run the tests after every change** with `dotnet test`. If it complains that files are locked, stop `dotnet watch` first (Ctrl+C): the running site locks its own files.

## Contents

1. [The big picture](#1-the-big-picture)
2. [Program.cs: where it all starts](#2-programcs-where-it-all-starts)
3. [Content: from JSON to C#](#3-content-from-json-to-c)
4. [Razor Pages: from C# to HTML](#4-razor-pages-from-c-to-html)
5. [The terminal: a small API](#5-the-terminal-a-small-api)
6. [The look: site.css](#6-the-look-sitecss)
7. [JavaScript: small and optional](#7-javascript-small-and-optional)
8. [Tests](#8-tests)
9. [Project A: a personal page](#9-project-a-a-personal-page)
10. [Project B: "now playing" from Spotify](#10-project-b-now-playing-from-spotify)
11. [When something breaks](#11-when-something-breaks)
12. [Glossary](#12-glossary)

---

## 1. The big picture

This is what happens when someone opens tokelomashiane.com:

```text
Browser ──► IIS, the web server at Absolute Hosting
              └─► your app (ASP.NET Core)
                    ├─ middleware: HTTPS, error pages, security headers
                    └─ an endpoint answers:
                         ├─ a Razor Page, like Pages/Index.cshtml  ──► HTML
                         ├─ /api/terminal (TerminalService)         ──► JSON
                         └─ a file in wwwroot, like css/site.css    ──► the file as it is
```

Your content (name, jobs, projects) isn't written into the pages. It's in JSON files in `Data/`, which `ContentService` reads once when the app starts. Pages ask `ContentService` for what they need.

Where to change what:

| I want to change... | Open |
| --- | --- |
| My details, skills, jobs, studies | `Data/profile.json` |
| Projects | `Data/projects.json` |
| What the home page shows | `Pages/Index.cshtml` |
| The header and footer | `Pages/Shared/_Layout.cshtml` |
| Colours, spacing, layout | `wwwroot/css/site.css` |
| Terminal commands | `Services/TerminalService.cs` |
| Start-up, addresses, settings | `Program.cs` |

All paths in this guide start from `src/Portfolio.Web/` unless they say otherwise.

**Try this**

1. Open the site, press F12 and choose the **Network** tab. Reload the page. You'll see the HTML, one CSS file, two small scripts and a few images. That's the whole site.
2. Type `help` in the terminal and watch the Network tab. Every command is a `POST` to `/api/terminal`. Click it to see what was sent (**Payload**) and what came back (**Response**).

---

## 2. Program.cs: where it all starts

`Program.cs` runs once, from top to bottom, when the app starts. It has four jobs.

**1. Register services.** The `builder.Services.Add...` lines list the classes that pages can ask for.

```csharp
builder.Services.AddSingleton(new ContentService(dataFolder));
builder.Services.AddSingleton<TerminalService>();
```

A page that needs `ContentService` just lists it in its constructor, and ASP.NET Core hands it over. That's **dependency injection**: your classes don't create the objects they depend on, they ask for them. It keeps classes small and makes them easy to test.

"Singleton" means one shared object for the whole app. There are two other lifetimes you'll meet: **scoped** (one per request, typical for database contexts) and **transient** (a new one every time). This site only needs singletons, because its services don't change after start-up.

**2. Build the app:** `var app = builder.Build();`

**3. Set up the middleware.** Every request passes through each `app.Use...` step, in order. Order matters: the status-code pages step comes before the endpoints, so that when a page answers "404", it can swap in the friendly page.

The security headers are a home-made middleware:

```csharp
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    // ...
    await next();   // pass the request on to the next step
});
```

**4. Map the endpoints:** which code answers which address.

- `app.MapStaticAssets()` serves the files in `wwwroot`.
- `app.MapRazorPages()` serves the pages in `Pages/`.
- `app.MapPost("/api/terminal", ...)` is a **minimal API**: an address plus a lambda that answers it. Whatever the lambda returns is sent back as JSON.
- `app.MapGet("/sitemap.xml", ...)` builds XML with LINQ to XML (`XElement`).

**Try this**

1. Add this line just above `app.Run();`, restart and open <http://localhost:5188/hello>:

   ```csharp
   app.MapGet("/hello", () => "Hello from C#!");
   ```

2. Say hello to a name. The `{name}` in the address fills the `name` parameter:

   ```csharp
   app.MapGet("/hello/{name}", (string name) => $"Hello, {name}!");
   ```

3. Comment out `app.UseStatusCodePagesWithReExecute(...)`, restart and open a page that doesn't exist. You get the browser's bare 404 instead of the site's page. Put the line back.

---

## 3. Content: from JSON to C#

`Data/profile.json` and `Models/Profile.cs` have the same shape. System.Text.Json, the JSON library built into .NET, reads the file and fills in a `Profile` object: `"firstName"` in the JSON goes into `FirstName` in C#.

Things to notice in `Models/Profile.cs` and `Models/Project.cs`:

| Code | Meaning |
| --- | --- |
| `public required string Name { get; init; }` | `required`: the JSON must have it, or the app stops with an error that names the file. `init`: set while the object is created, read-only after that. |
| `public string? Website { get; init; }` | The `?` means "may be null". The compiler then reminds you to check before using it. |
| `= [];` and `= "";` | Defaults, for when the JSON leaves a field out. |
| `[JsonIgnore]` | Worked out in C#, not read from the JSON. See `CvDownloadName`. |
| `ProjectStatus` | An **enum**: a fixed list of choices. `JsonStringEnumConverter` turns `"Live"` in the JSON into `ProjectStatus.Live`. |

Now open `Services/ContentService.cs`:

- The constructor loads both files with `LoadJson<T>()`. The `<T>` makes it a **generic** method: one method that can load any type.
- `CheckProjects()` refuses bad slugs at start-up, and `CheckCvVersions()` does the same for the versions of the CV. A site that won't start is annoying, but it's better than a site with broken links that nobody notices.
- The rest is **LINQ**, C#'s way of asking questions about lists:

  ```csharp
  Projects.Where(project => project.Featured)               // only the featured ones
  Projects.SelectMany(project => project.Tech)              // every tag of every project, in one list
          .Distinct(StringComparer.OrdinalIgnoreCase)       // without duplicates
          .Order(StringComparer.OrdinalIgnoreCase)          // A to Z
  ```

  `project => project.Featured` is a **lambda**: a tiny function. Read it as "for each project, give back `project.Featured`".

**Try this**

1. Break the JSON on purpose: delete a comma in `Data/projects.json` and restart. Read the error: it names the file and the line. Then undo your change:

   ```powershell
   git restore src/Portfolio.Web/Data/projects.json
   ```

2. Add a field. In `profile.json` add `"favouriteGames": ["Halo", "Call of Duty"],`. In `Profile.cs` add:

   ```csharp
   /// <summary>Games I like. Shown in the About section.</summary>
   public List<string> FavouriteGames { get; init; } = [];
   ```

   Then show it in the About section of `Pages/Index.cshtml`:

   ```cshtml
   <p>Favourite games: @string.Join(", ", profile.FavouriteGames)</p>
   ```

3. Write some LINQ. Add a method to `ContentService` that counts the projects with a given status, and a test for it in `ContentServiceTests.cs`:

   ```csharp
   public int CountWithStatus(ProjectStatus status) =>
       Projects.Count(project => project.Status == status);
   ```

---

## 4. Razor Pages: from C# to HTML

A page is two files:

- `Pages/Index.cshtml`: HTML, with bits of C# after `@` signs.
- `Pages/Index.cshtml.cs`: the **page model**, plain C#. Its `OnGet()` method runs when someone opens the page, and its properties hold the data the `.cshtml` shows.

The address comes from the folder and the file name: `Pages/Projects/Index.cshtml` is `/projects`. A page can also choose its own address: `Pages/Projects/Details.cshtml` starts with `@page "/projects/{slug}"`, so `/projects/portfolio-site` opens it with `slug` set to `portfolio-site`.

A `?` makes part of the address optional. `Pages/Cv.cshtml` starts with `@page "/cv/{version?}"`, so `/cv` and `/cv/it-support` both open it, and its `OnGet(string? version)` gets `null` or `"it-support"`. An unknown version returns `NotFound()`, which shows the "Page not found" page.

Razor in one table:

| Razor | What it does |
| --- | --- |
| `@profile.Name` | Prints a value. It's **HTML-encoded**, so a `<script>` in your JSON shows up as text instead of running. |
| `@if (...) { }`, `@foreach (...) { }` | Normal C# `if` and `foreach`, with HTML inside. |
| `@{ var x = 1; }` | A block of C# code. |
| `@* ... *@` | A comment that never reaches the browser. |
| `asp-page="/Projects/Index"` | A **tag helper**: builds the right link for you, even if addresses change. |
| `asp-append-version="true"` | Adds `?v=...` to a CSS or JS link, so browsers fetch the new file after you change it. |
| `<partial name="_ProjectCard" model="project" />` | Inserts a reusable piece of a page. |

The other files in `Pages/`:

- `Shared/_Layout.cshtml` wraps every page: the `<head>`, header and footer. `@RenderBody()` is where the page goes. A page can add scripts at the bottom with `@section Scripts { ... }`, which the layout prints with `RenderSectionAsync("Scripts")`.
- `Shared/_ProjectCard.cshtml` and `Shared/_TimelineEntry.cshtml` are **partials**: pieces used by other pages.
- `_ViewImports.cshtml` holds `@using` lines that every page shares.
- `ViewData["Title"] = "..."` at the top of a page sets the browser tab's title. The layout reads it.

**Try this**

1. Move the About section above Selected work in `Pages/Index.cshtml`. Save and refresh.
2. Show the project number on each card. In `_ProjectCard.cshtml`, add `<span>#@Model.Number.ToString("00")</span>` inside `card__meta`.
3. Make a partial. The intro and the contact section both list your social links. Move one of those lists into `Pages/Shared/_SocialLinks.cshtml` and use it in both places.

---

## 5. The terminal: a small API

Here's the full journey of a command:

```text
You type "skills" and press Enter
  └─► terminal.js sends  POST /api/terminal   { "input": "skills" }
        └─► Program.cs: app.MapPost("/api/terminal", ...)
              └─► TerminalService.Execute("skills")  returns a TerminalResult
        ◄── the reply, as JSON: { "lines": [ { "text": "Skills:", "style": "heading" }, ... ] }
  ◄── terminal.js prints each line
```

Things to notice in `Services/TerminalService.cs`:

- `TerminalLine` and `TerminalResult` are **records**: small classes for holding data, written in one line. ASP.NET Core turns them into JSON for you.
- The commands live in a `Dictionary<string, Command>`. `StringComparer.OrdinalIgnoreCase` makes `HELP` and `help` the same key.
- `Func<string, TerminalResult>` is a method stored in a variable. That's what lets each dictionary entry carry its own code.
- `Hidden: true` hides a command from `help`. Those are the Easter eggs: `sudo`, `games`, `ring`, `honest` and a few more.
- Safety: input is capped at `MaxInputLength`, and `terminal.js` prints with `textContent`, never `innerHTML`, so nothing typed into the terminal can turn into HTML or a script.

**Try this**

1. Add a `coffee` command and a test for it: the README shows both. Then hide it from `help`.
2. Add `tech <name>`, which lists the projects that use a technology (`tech java`). `ContentService.ProjectsUsing()` already does the filtering.
3. Call your API by hand. Open the browser's console (F12, **Console**) on your site and run:

   ```js
   fetch('/api/terminal', {
       method: 'POST',
       headers: { 'Content-Type': 'application/json' },
       body: JSON.stringify({ input: 'whoami' })
   }).then(response => response.json()).then(console.log)
   ```

---

## 6. The look: site.css

All the styling is in one file, `wwwroot/css/site.css`, in 17 numbered sections. The list at the top says what's where, and searching for `== 6.` jumps to section 6.

- **Design tokens** (section 1). Colours, fonts and sizes are **CSS variables** such as `--accent`. Everything else uses them: `color: var(--accent)`. The colours come from blue sci-fi concept art: the light theme is a misty blue-grey day with navy links and buttons, and the dark theme a navy night with periwinkle ones. They're chosen to be easy on the eyes for a long time: no pure white or black, soft contrast and muted colours.
- **Dark mode** is the same variables with darker values, inside `@media (prefers-color-scheme: dark)`. That's why one block of CSS can switch the whole site.
- **The picture** behind the intro, `img/scene.svg`, is an SVG: a text file of shapes, which you can open in VS Code. It has its own `<style>` block with day colours and a `prefers-color-scheme: dark` block with night colours, the same trick as `site.css`. Section 6 puts it behind the text with `position: absolute` and `z-index: -1`, and `object-fit: cover` lets it fill the space without stretching. `tools/make-scene.ps1` draws it.
- **Responsive layout.** `.container` keeps lines a readable width. The project grid is one column on phones and two from 720 pixels up (`@media (min-width: 720px)`). `clamp(min, preferred, max)` lets sizes grow with the screen between two limits.
- **Class names** follow a pattern called BEM: `block__element--modifier`. `.card` is a block, `.card__title` is part of it, and `.btn--primary` is a variation of `.btn`. You can tell from a class name where its styles live.
- **Small helpers**: `.visually-hidden` (for screen readers only) and `:focus-visible` (the outline keyboard users see).
- **The last section** turns animations off for people who ask their device for less motion, and sets up printing for the CV.

**Try this**

1. Change `--accent` to another calm colour, such as the dusk purple `#594d75`, in both the light and the dark block (use a lighter shade in the dark one). A few files can't read `site.css` and repeat the colours: "Change colours and fonts" in the README lists them.
2. See dark mode without changing your computer's settings: press F12, then Ctrl+Shift+P, type "dark" and choose **Emulate CSS prefers-color-scheme: dark**.
3. Show three project cards per row on wide screens. Add a `@media (min-width: 1000px)` rule under the existing one.
4. Right-click anything on the page, choose **Inspect**, and change its CSS live in the **Styles** panel. When you like it, copy the change into `site.css`.

---

## 7. JavaScript: small and optional

There are two scripts, and the site still works without them. That's called **progressive enhancement**: the HTML does the job, and JavaScript makes it nicer. Without JavaScript the terminal shows a short note instead.

Each file is wrapped in `(() => { ... })()`. This runs the code straight away while keeping its variables private, so they can't clash with other scripts.

- **`site.js`**: the Copy button next to your email, and the Print button on the CV page.
- **`terminal.js`**: sends commands with `fetch` and `await`, prints the reply, and handles the keyboard: up and down for the history, Tab to complete a command, Ctrl+L to clear.

HTML passes settings to scripts through `data-` attributes. The terminal's `<div ... data-endpoint="/api/terminal">` arrives in `terminal.js` as `root.dataset.endpoint`.

**Try this**

1. Don't save the same command twice in a row. In `terminal.js`, find `history.push(text);` and only run it when `text` is different from the last entry, `history.at(-1)`.
2. Keep the history after a reload. Save the `history` array in `sessionStorage` after each command (`JSON.stringify`), and read it back when the page loads (`JSON.parse`). Wrap both in `try`/`catch`, because some browsers block storage.
3. Watch the code run. Press F12, open **Sources**, find `terminal.js` and click the line number next to `history.push(text);` to set a breakpoint. Run a command: the browser pauses there. Hover over a variable to see its value, then press F8 to carry on.

---

## 8. Tests

The tests are in `tests/Portfolio.Web.Tests/` and use **xUnit**.

- `[Fact]` marks a test. `[Theory]` with `[InlineData(...)]` runs the same test with different values.
- `Assert.Equal`, `Assert.Contains`, `Assert.True` and `Assert.Throws` check results. A failed check stops the test and prints what went wrong.
- Most tests have three parts, separated by blank lines: set things up, do the thing, check the result. People call it **Arrange, Act, Assert**.

There are three kinds here:

| Kind | Example | What it does |
| --- | --- | --- |
| Content tests | `ContentServiceTests` | Check the real JSON files: valid slugs, files that exist, `https://` links |
| Unit tests | `TerminalServiceTests` | Call one class directly, with no website running |
| Integration tests | `SiteTests` | Start the whole site in memory with `WebApplicationFactory` and request real pages |

Run them all with `dotnet test`, or just one class:

```powershell
dotnet test --filter "FullyQualifiedName~TerminalServiceTests"
```

When a test fails, read its message first: many of them say exactly what to fix.

**Try this**

1. Change a slug in `projects.json` to `"My App"` and run `dotnet test`. Read the failure, then undo.
2. Write a test for the hidden `ping` command.
3. Try **test-driven development**: write a test for a `version` command that doesn't exist yet, watch it fail, then write the command until it passes.

---

## 9. Project A: a personal page

**Goal:** a `/me` page with what you're playing and listening to, read from a JSON file. Allow an evening.

**You'll practise:** adding a model, loading a new file, a new Razor Page, a link in the layout, the sitemap and a test.

> Like the rest of the site, this page is public. Keep it to things you're happy for anyone to see: no location or contact details.

### A1. The data

Create `Data/personal.json`, with your own words in the notes:

```json
{
  "intro": "A few things I enjoy when I'm not writing code.",
  "playing": [
    { "title": "Halo", "note": "What you like about it." },
    { "title": "Call of Duty", "note": "" }
  ],
  "listening": [
    { "title": "An album or artist you like", "note": "Why you like it." }
  ]
}
```

### A2. The model

Create `Models/Personal.cs`, shaped like the JSON:

```csharp
namespace Portfolio.Web.Models;

/// <summary>The personal page (/me). Loaded from Data/personal.json.</summary>
public class Personal
{
    public string Intro { get; init; } = "";
    public List<Favourite> Playing { get; init; } = [];
    public List<Favourite> Listening { get; init; } = [];
}

/// <summary>One game, album, show or book.</summary>
public class Favourite
{
    public required string Title { get; init; }
    public string Note { get; init; } = "";
}
```

### A3. Load it

In `Services/ContentService.cs`, add a property next to `Projects`:

```csharp
/// <summary>The personal page's content, from Data/personal.json.</summary>
public Personal Personal { get; }
```

Then load it in the constructor:

```csharp
var personalPath = Path.Combine(dataFolder, "personal.json");
Personal = File.Exists(personalPath) ? LoadJson<Personal>(personalPath) : new Personal();
```

Why `File.Exists`? Some tests build a temporary `Data` folder with only `profile.json` and `projects.json`. Try a plain `LoadJson<Personal>(personalPath)` first, run `dotnet test` and watch those tests fail. Making the file optional fixes it.

### A4. The page

Create `Pages/Me.cshtml.cs`:

```csharp
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Models;
using Portfolio.Web.Services;

namespace Portfolio.Web.Pages;

/// <summary>The personal page: /me.</summary>
public class MeModel(ContentService content) : PageModel
{
    public Personal Personal => content.Personal;

    public void OnGet()
    {
    }
}
```

And `Pages/Me.cshtml`:

```cshtml
@page
@model MeModel
@{
    ViewData["Title"] = "Away from the keyboard";
    ViewData["Description"] = "What I'm playing and listening to.";
}

<section class="section">
    <div class="container prose">
        <h1>Away from the keyboard</h1>
        <p>@Model.Personal.Intro</p>

        <h2>Playing</h2>
        <ul class="bullets">
            @foreach (var game in Model.Personal.Playing)
            {
                <li><strong>@game.Title</strong> @game.Note</li>
            }
        </ul>

        <h2>Listening to</h2>
        <ul class="bullets">
            @foreach (var music in Model.Personal.Listening)
            {
                <li><strong>@music.Title</strong> @music.Note</li>
            }
        </ul>
    </div>
</section>
```

### A5. Link to it

In `Pages/Shared/_Layout.cshtml`, add a line to the menu, before the CV link:

```cshtml
<li><a asp-page="/Me">Me</a></li>
```

Check the menu on a phone-sized screen too (F12, then the phone icon at the top left of DevTools).

### A6. Tell search engines

In `Program.cs`, add `"/me"` to the sitemap's list:

```csharp
var paths = new List<string> { "/", "/projects", "/cv", "/me" };
```

### A7. Test it

In `tests/Portfolio.Web.Tests/SiteTests.cs`, add `[InlineData("/me")]` to `Page_loads`. Run `dotnet test`, then restart the site and open <http://localhost:5188/me>.

**Make it yours:** add a "watching" or "reading" list, give each item a link, or show `playing` as small cards using the `.card` styles from the home page.

---

## 10. Project B: "now playing" from Spotify

**Goal:** show the song you're listening to on your `/me` page, with its cover, linked to Spotify. Do project A first.

**You'll practise:** OAuth 2.0, `HttpClient`, settings and secrets, caching, and coping when another service is down. These come up in almost every real job.

### Before you start

Spotify changes its rules from time to time. As of December 2026:

- **You need Spotify Premium.** New apps start in development mode. Since February 2026 the owner of a development-mode app needs Premium, and only people you add by hand can use the app. That's fine here: you only need yourself.
- **Your test address must be `127.0.0.1`.** Spotify only accepts `https://` redirect addresses, except loopback addresses such as `http://127.0.0.1:5188/callback`. The name `localhost` isn't allowed.
- **Your login lasts six months.** The refresh token from step B2 stops working six months after you get it, and using it doesn't extend that. Put a reminder in your calendar to repeat step B2.
- **Follow Spotify's terms.** Spotify's Developer Terms and Design Guidelines apply to anything you show. Linking the song back to Spotify, as this code does, is part of that. Read them before you publish.

Check these pages if something doesn't match:
- [Redirect URIs](https://developer.spotify.com/documentation/web-api/concepts/redirect_uri)
- [Authorization](https://developer.spotify.com/documentation/web-api/concepts/authorization)
- [Refresh tokens](https://developer.spotify.com/documentation/web-api/concepts/refresh-tokens)
- [Refresh token expiry](https://developer.spotify.com/blog/2026-06-18-refresh-token-expiration)
- [Get Currently Playing Track](https://developer.spotify.com/documentation/web-api/reference/get-the-users-currently-playing-track)
- [February 2026 changes](https://developer.spotify.com/documentation/web-api/tutorials/february-2026-migration-guide)

### How it works

Spotify won't tell just anyone what you're listening to. You prove that your website is allowed with **OAuth 2.0**:

1. **Once, by hand:** you log in to Spotify and approve your app. Spotify gives you a **refresh token**, a long-lived key that lets your site read what you're playing, and nothing else (that's what **scopes** limit).
2. **At most once an hour, automatically:** your site swaps the refresh token for an **access token**, which works for an hour.
3. **On each visit:** your site shows the access token to Spotify and asks what's playing.
4. **The answer is kept for a minute**, so however many people visit, Spotify gets asked about once a minute at most.

Your **client secret** and **refresh token** are passwords. They live on the server only: never in Git, never in JavaScript, never in a file that visitors can download. Everything below is built around that.

### B1. Create a Spotify app

1. Log in at the [Spotify developer dashboard](https://developer.spotify.com/dashboard) and choose **Create app**.
2. Give it a name and a description, for example "My portfolio".
3. Under **Redirect URIs**, add `http://127.0.0.1:5188/callback` exactly.
4. Under the APIs, tick **Web API**, accept the terms and save.
5. Open the app's **Settings**. You need the **Client ID** and the **Client secret** (click "View client secret").

### B2. Get a refresh token (once, by hand)

1. Paste this address into your browser, with your Client ID in place of `YOUR_CLIENT_ID`:

   ```text
   https://accounts.spotify.com/authorize?response_type=code&client_id=YOUR_CLIENT_ID&scope=user-read-currently-playing%20user-read-recently-played&redirect_uri=http%3A%2F%2F127.0.0.1%3A5188%2Fcallback&state=pick-any-words
   ```

   The `scope` asks for two permissions: what's playing now, and what you played recently (for an idea in step B10).
2. Log in and choose **Agree**. Spotify sends your browser to `http://127.0.0.1:5188/callback?code=...&state=pick-any-words`. The page itself shows an error or "Page not found", because nothing answers that address yet. That's fine: everything you need is in the address bar.
3. Check that `state` is what you sent. (Real apps use a random `state` to block forged logins. It's a good habit.)
4. Copy the long value after `code=`, up to `&state`. It only works once and only for a few minutes, so do the next step straight away.
5. In PowerShell, in the repository folder, swap the code for tokens. `Read-Host` asks for each value, which keeps your secrets out of PowerShell's history file:

   ```powershell
   $clientId = Read-Host "Client ID"
   $clientSecret = Read-Host "Client secret"
   $code = Read-Host "Code from the address bar"
   $login = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${clientId}:${clientSecret}"))
   $reply = Invoke-RestMethod -Method Post -Uri "https://accounts.spotify.com/api/token" -Headers @{ Authorization = "Basic $login" } -Body @{ grant_type = "authorization_code"; code = $code; redirect_uri = "http://127.0.0.1:5188/callback" }
   if ($reply.refresh_token) { "Got a refresh token." }
   ```

   Keep this PowerShell window open for step B3.

### B3. Keep the secrets on your PC

.NET's **user secrets** store settings in your Windows profile, outside the repository, so they can't end up on GitHub. The site reads them automatically when it runs on your PC. In the same PowerShell window:

```powershell
dotnet user-secrets init --project src/Portfolio.Web
dotnet user-secrets set "Spotify:ClientId" $clientId --project src/Portfolio.Web
dotnet user-secrets set "Spotify:ClientSecret" $clientSecret --project src/Portfolio.Web
dotnet user-secrets set "Spotify:RefreshToken" $reply.refresh_token --project src/Portfolio.Web
```

`init` adds a `UserSecretsId` line to `Portfolio.Web.csproj`. That's only an ID, so it's safe to commit. `dotnet user-secrets list --project src/Portfolio.Web` shows what's stored.

### B4. A class for the settings

Create `Services/SpotifyOptions.cs`. ASP.NET Core fills it from the `Spotify:...` settings, wherever they come from:

```csharp
namespace Portfolio.Web.Services;

/// <summary>
/// Your Spotify app's settings. They're passwords, so they live in user secrets on your PC
/// and in appsettings.Production.json on the server: never in a file that goes to GitHub.
/// </summary>
public class SpotifyOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RefreshToken { get; set; } = "";

    /// <summary>True when all three are filled in. Until then, the site doesn't call Spotify.</summary>
    public bool IsConfigured => ClientId != "" && ClientSecret != "" && RefreshToken != "";
}
```

### B5. The service that talks to Spotify

Create `Services/SpotifyService.cs`. Read the comments: they explain each step.

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Portfolio.Web.Services;

/// <summary>A song, ready to show on the page.</summary>
public record NowPlaying(string Track, string Artists, string? CoverUrl, string SpotifyUrl, bool IsPlaying);

/// <summary>
/// Asks Spotify what you're listening to. Returns null when nothing is playing, when Spotify
/// isn't set up, or when something goes wrong. The page then simply leaves the card out.
/// </summary>
public class SpotifyService(
    HttpClient http,
    IOptions<SpotifyOptions> options,
    IMemoryCache cache,
    ILogger<SpotifyService> logger)
{
    // Spotify's JSON uses names like "is_playing". This matches them to C# names like IsPlaying.
    private static readonly JsonSerializerOptions SnakeCase = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly SpotifyOptions _settings = options.Value;

    public async Task<NowPlaying?> GetNowPlayingAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.IsConfigured)
        {
            return null;
        }

        // Keep the answer for a minute, so Spotify isn't asked on every visit.
        return await cache.GetOrCreateAsync("spotify:now-playing", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);

            try
            {
                return await FetchNowPlayingAsync(cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                // Spotify is down, or the connection is. That's no reason to break the page.
                logger.LogWarning(ex, "Couldn't reach Spotify.");
                return null;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Not the visitor leaving: Spotify took longer than the timeout in step B6.
                logger.LogWarning(ex, "Spotify took too long to answer.");
                return null;
            }
        });
    }

    private async Task<NowPlaying?> FetchNowPlayingAsync(CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);
        if (accessToken is null)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.spotify.com/v1/me/player/currently-playing");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return null; // an empty reply: nothing is playing
        }

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Spotify answered {Status} when asked what's playing.", (int)response.StatusCode);
            return null;
        }

        var reply = await response.Content.ReadFromJsonAsync<CurrentlyPlayingReply>(SnakeCase, cancellationToken);
        var track = reply?.Item;
        if (reply is null || track is null)
        {
            return null; // an advert or a podcast: no song to show
        }

        return new NowPlaying(
            Track: track.Name,
            Artists: string.Join(", ", track.Artists.Select(artist => artist.Name)),
            CoverUrl: track.Album.Images.LastOrDefault()?.Url, // the list goes from biggest to smallest
            SpotifyUrl: track.ExternalUrls.Spotify,
            IsPlaying: reply.IsPlaying);
    }

    private async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        // An access token works for an hour, so keep it and reuse it.
        if (cache.TryGetValue("spotify:access-token", out string? saved))
        {
            return saved;
        }

        // If Spotify sent a newer refresh token earlier (see below), use that one.
        var refreshToken = cache.Get<string>("spotify:refresh-token") ?? _settings.RefreshToken;

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://accounts.spotify.com/api/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken
            })
        };

        // "Basic" login: your client ID and secret, joined with a colon, in Base64.
        var login = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_settings.ClientId}:{_settings.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", login);

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // 400 with "invalid_grant" means the refresh token has run out (after six months)
            // or was cancelled. Trying again won't help: do step B2 again.
            logger.LogError("Spotify refused the refresh token ({Status}). Get a new one (study guide, step B2).", (int)response.StatusCode);
            return null;
        }

        var token = await response.Content.ReadFromJsonAsync<TokenReply>(SnakeCase, cancellationToken);
        if (token is null)
        {
            return null;
        }

        // Spotify sometimes sends a new refresh token, and then the old one stops working.
        // Keep the new one for as long as the app runs (step B10 has a longer-lasting fix).
        if (!string.IsNullOrEmpty(token.RefreshToken) && token.RefreshToken != refreshToken)
        {
            cache.Set("spotify:refresh-token", token.RefreshToken);
            logger.LogWarning("Spotify sent a new refresh token. See the study guide, step B10.");
        }

        // Keep the access token a minute less than it lasts, so we never use one that has just run out.
        cache.Set("spotify:access-token", token.AccessToken, TimeSpan.FromSeconds(token.ExpiresIn - 60));
        return token.AccessToken;
    }

    // The parts of Spotify's replies that we use. Spotify sends much more; the rest is ignored.
    private record TokenReply(string AccessToken, int ExpiresIn, string? RefreshToken);
    private record CurrentlyPlayingReply(bool IsPlaying, TrackReply? Item);
    private record TrackReply(string Name, List<ArtistReply> Artists, AlbumReply Album, LinksReply ExternalUrls);
    private record ArtistReply(string Name);
    private record AlbumReply(List<ImageReply> Images);
    private record ImageReply(string Url);
    private record LinksReply(string Spotify);
}
```

A few things worth understanding here:

- **`async` and `await`.** Waiting for Spotify takes time. `await` lets the server handle other visitors in the meantime instead of sitting idle.
- **`CancellationToken`.** If the visitor closes the tab, ASP.NET Core cancels the token and the Spotify call stops early. That's why the second `catch` checks it: a visitor leaving isn't a Spotify problem worth logging.
- **`catch ... when (...)`** is an exception filter: the `catch` only runs when the condition is true.
- **`IMemoryCache`** keeps values in memory for a set time. It's what keeps you well inside Spotify's limits.
- **`using var`** cleans up the request and response objects when the method ends.

### B6. Register it

In `Program.cs`, next to the other services:

```csharp
// Spotify "now playing" (docs/STUDY-GUIDE.md, part 10)
builder.Services.Configure<SpotifyOptions>(builder.Configuration.GetSection("Spotify"));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<SpotifyService>(client => client.Timeout = TimeSpan.FromSeconds(5));
```

`AddHttpClient<SpotifyService>` creates a **typed client**: ASP.NET Core gives `SpotifyService` an `HttpClient` and looks after its connections for you. The five-second timeout means a slow Spotify can't hold up your page for long.

### B7. Show it on /me

Update `Pages/Me.cshtml.cs`. The page now waits for Spotify, so `OnGet` becomes `OnGetAsync`:

```csharp
public class MeModel(ContentService content, SpotifyService spotify) : PageModel
{
    public Personal Personal => content.Personal;

    /// <summary>The song you're listening to, or null.</summary>
    public NowPlaying? NowPlaying { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        NowPlaying = await spotify.GetNowPlayingAsync(cancellationToken);
    }
}
```

In `Pages/Me.cshtml`, above "Listening to":

```cshtml
@if (Model.NowPlaying is not null)
{
    var song = Model.NowPlaying;
    <a class="now-playing" href="@song.SpotifyUrl" target="_blank" rel="noopener">
        @if (song.CoverUrl is not null)
        {
            <img src="@song.CoverUrl" alt="" width="64" height="64" />
        }
        <span>
            <span class="now-playing__label">@(song.IsPlaying ? "Listening now on Spotify" : "Paused on Spotify")</span>
            <strong>@song.Track</strong>
            <span>@song.Artists</span>
        </span>
    </a>
}
```

And in `site.css`, just above section 17 (Reduced motion & printing):

```css
/* "Now playing" on /me */
.now-playing {
    display: inline-flex;
    align-items: center;
    gap: 14px;
    padding: 12px 18px 12px 12px;
    border: 1px solid var(--border);
    border-radius: var(--radius);
    background: var(--surface);
    color: var(--text);
    text-decoration: none;
}

.now-playing img { border-radius: 6px; }

.now-playing > span {
    display: grid;
    line-height: 1.4;
}

.now-playing__label {
    color: var(--text-muted);
    font-size: .8rem;
}
```

Play something on Spotify, restart the site and open <http://localhost:5188/me>.

### B8. Put the secrets on the live site

The server needs the same three settings. ASP.NET Core reads `appsettings.Production.json` on the live site, so put them there.

1. Make a file called `appsettings.Production.json` **outside the repository**, for example on your desktop:

   ```json
   {
     "Spotify": {
       "ClientId": "your client ID",
       "ClientSecret": "your client secret",
       "RefreshToken": "your refresh token"
     }
   }
   ```

2. Upload it over FTP to the site's root folder, next to `Portfolio.Web.dll` and `appsettings.json`. Not into `wwwroot`.
3. Restart the app: upload `app_offline.htm`, then delete it (see [DEPLOYMENT.md](DEPLOYMENT.md)).
4. Check that nobody can download it: open `https://tokelomashiane.com/appsettings.Production.json`. You should get the "Page not found" page. Only files in `wwwroot` are ever sent to visitors.

`.gitignore` already lists `appsettings.Production.json`, so even a copy in the repository folder would never be committed. Your updates don't touch the file either, because it isn't in `publish/`. Delete the copy on your desktop once it's uploaded.

### B9. Testing and failures

Think through what happens when things go wrong. That's a big part of working with other people's APIs:

| Situation | What happens |
| --- | --- |
| The settings are missing | `IsConfigured` is false, the card isn't shown, and Spotify is never called. |
| Nothing is playing | Spotify replies "204 No Content", and the card isn't shown. |
| Spotify is down or slow | After five seconds the call gives up, a warning goes in the log, and the card isn't shown. |
| The refresh token has run out | Spotify replies "400 invalid_grant", an error goes in the log, and the card isn't shown. Do step B2 again. |
| Too many requests (429) | The card isn't shown, and the one-minute cache keeps the next tries spread out. |

In every case the rest of the page still works. That's the point of returning `null` instead of throwing an exception.

**Tests.** Add `[InlineData("/me")]` to `Page_loads` if you haven't already. One catch: on your PC the tests read your user secrets, so loading `/me` in a test would call the real Spotify. Tests shouldn't depend on the internet, so give them a copy of the site with Spotify switched off. Create `tests/Portfolio.Web.Tests/TestSite.cs`:

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Web.Services;

namespace Portfolio.Web.Tests;

/// <summary>
/// The site as the tests see it: the same as the real one, but with Spotify switched off,
/// so no test ever calls the real Spotify.
/// </summary>
public class TestSite : WebApplicationFactory<Program>
{
    // Runs after Program.cs has registered its services, so this setting wins.
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
            services.Configure<SpotifyOptions>(spotify => spotify.RefreshToken = ""));
}
```

Then make `SiteTests` use it, in `SiteTests.cs`:

```csharp
public class SiteTests(TestSite factory) : IClassFixture<TestSite>
```

A harder exercise: test `SpotifyService` itself without the internet, by giving it an `HttpClient` built on a fake `HttpMessageHandler` that returns JSON you wrote.

### B10. Ideas to go further

- **Recently played.** When nothing is playing, show the last song instead: `GET https://api.spotify.com/v1/me/player/recently-played?limit=1`. You already asked for the `user-read-recently-played` scope in step B2.
- **Live updates.** Add `app.MapGet("/api/now-playing", ...)` that returns `Results.Ok(song)`, or `Results.NoContent()` when there's nothing, plus a small script that asks every minute and updates the card with `textContent`.
- **Keep new refresh tokens.** If your log says "Spotify sent a new refresh token", the one in `appsettings.Production.json` will stop working when the app restarts, and IIS restarts apps regularly. Fix it by saving the new token in a file that only the server can read, such as `App_Data/spotify-refresh-token.txt` (a folder outside `wwwroot`), and reading that file before the setting. Your host may need to allow the app to write to that folder.
- **Privacy.** Everything you play becomes public. You could show only music and skip podcasts, or show the card only during the day.

---

## 11. When something breaks

| Problem | What to try |
| --- | --- |
| The site won't start | Read the end of the terminal output. JSON mistakes name the file and the line. |
| A page shows an error | On your PC you see the full error, with the file and line. On the live site visitors see the friendly error page, and the details go to the log. |
| My change doesn't show | JSON needs a restart (Ctrl+R in `dotnet watch`). For CSS, press Ctrl+F5 to skip the browser's cache. Check you edited the file you think you did. |
| `dotnet test` says files are locked | The site is still running. Stop `dotnet watch` (Ctrl+C), then test. |
| A button or the terminal does nothing | F12, then **Console**: red text is a JavaScript error, with the file and line. The **Network** tab shows requests that failed. |
| I want to undo everything | `git status` shows what changed, `git diff` shows how, and `git restore <file>` puts a file back. |
| I'm stuck | Write down what you did, what you expected and what happened instead, with the exact error. Half the time that's enough to see the answer. If not, it's exactly what to ask a person or an AI. |

---

## 12. Glossary

| Word | Meaning |
| --- | --- |
| **Access token** | A short-lived key (about an hour) that lets an app call an API for you. |
| **API** | Code that other programs call over the web. The terminal's `/api/terminal` is a small one. |
| **ARIA** | HTML attributes such as `aria-label` and `role` that tell screen readers what something is. |
| **async / await** | Lets code wait for something slow (a network call) without blocking everything else. |
| **CSS variable** | A named value such as `--accent`, used with `var(--accent)`. |
| **Dependency injection** | Classes ask for what they need in their constructor, and the framework provides it. |
| **Endpoint** | Code that answers one address, like a Razor Page or a `MapGet`. |
| **Generic** | Code that works with any type, written with `<T>`, like `List<T>` or `LoadJson<T>`. |
| **JSON** | A text format for data: `{ "name": "value" }`. |
| **Lambda** | A small unnamed function: `project => project.Featured`. |
| **LINQ** | C#'s methods for asking questions about lists: `Where`, `Select`, `OrderBy`... |
| **Middleware** | A step that every request passes through, such as adding security headers. |
| **Minimal API** | An endpoint written as one `app.MapGet(...)` or `app.MapPost(...)` line. |
| **OAuth 2.0** | The standard way to let an app act for you on another service without giving it your password. |
| **Page model** | The C# class behind a Razor Page (`Index.cshtml.cs`). |
| **Partial** | A reusable piece of a Razor page, such as `_ProjectCard.cshtml`. |
| **Progressive enhancement** | Building a page that works without JavaScript, then using JavaScript to make it nicer. |
| **Record** | A short way to write a class that just holds data. |
| **Refresh token** | A long-lived key used to get new access tokens. Treat it like a password. |
| **Scope** | What an OAuth token is allowed to do, such as `user-read-currently-playing`. |
| **sessionStorage / localStorage** | Small key-value storage in the browser: until the tab closes, or until it's cleared. |
| **Singleton** | One shared object for the whole app. |
| **Slug** | The readable part of an address: `portfolio-site` in `/projects/portfolio-site`. |
| **Tag helper** | An `asp-` attribute in Razor that writes HTML for you, such as `asp-page`. |
| **User secrets** | .NET's way of keeping passwords for local development outside your project folder. |
