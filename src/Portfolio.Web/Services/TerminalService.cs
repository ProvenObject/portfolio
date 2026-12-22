using System.Globalization;
using Portfolio.Web.Models;

namespace Portfolio.Web.Services;

/// <summary>What the browser sends: whatever the visitor typed.</summary>
public record TerminalRequest(string? Input);

/// <summary>One line of terminal output.</summary>
/// <param name="Text">The text to print.</param>
/// <param name="Style">
/// How the line looks: "text", "muted", "accent", "heading" or "error".
/// Each one matches a CSS class in site.css (.t-line--accent and so on).
/// </param>
/// <param name="Href">Optional link. When set, the line is clickable.</param>
public record TerminalLine(string Text, string Style = "text", string? Href = null);

/// <summary>The reply sent back to the browser (as JSON).</summary>
/// <param name="Lines">Lines to print, in order.</param>
/// <param name="Clear">true = wipe the screen before printing.</param>
public record TerminalResult(IReadOnlyList<TerminalLine> Lines, bool Clear = false);

/// <summary>
/// The brain of the terminal on the home page.
/// The browser (wwwroot/js/terminal.js) POSTs what the visitor typed to /api/terminal,
/// this class works out the reply, and the browser prints it.
/// </summary>
/// <remarks>
/// To add a command:
///   1. Add an entry to the dictionary in the constructor.
///   2. Write a small method that returns a TerminalResult.
/// That's it: "help" lists it automatically. Then add a test in TerminalServiceTests.cs.
/// </remarks>
public class TerminalService
{
    /// <summary>Longest input we accept, so nobody can send us a novel.</summary>
    public const int MaxInputLength = 120;

    /// <summary>
    /// One command. <c>Func&lt;string, TerminalResult&gt;</c> means "a method that takes the
    /// argument text and returns a TerminalResult". Hidden commands still work, they just
    /// aren't listed by "help". Easter eggs!
    /// </summary>
    private sealed record Command(string Usage, string Description, Func<string, TerminalResult> Run, bool Hidden = false);

    private readonly ContentService _content;
    private readonly Dictionary<string, Command> _commands;

    public TerminalService(ContentService content)
    {
        _content = content;

        // The key is what the visitor types. StringComparer.OrdinalIgnoreCase = "HELP" works too.
        // "_ =>" means "ignore the argument".
        _commands = new Dictionary<string, Command>(StringComparer.OrdinalIgnoreCase)
        {
            ["help"] = new("help", "list available commands", _ => Help()),
            ["whoami"] = new("whoami", "who am I?", _ => WhoAmI()),
            ["projects"] = new("projects", "list my projects", _ => ListProjects()),
            ["project"] = new("project <number>", "details for one project, e.g. 'project 1'", ShowProject),
            ["skills"] = new("skills", "my current loadout", _ => Skills()),
            ["experience"] = new("experience", "work history", _ => Timeline("Experience", _content.Profile.Experience)),
            ["education"] = new("education", "studies", _ => Timeline("Education", _content.Profile.Education)),
            ["contact"] = new("contact", "how to reach me", _ => Contact()),
            ["cv"] = new("cv", "download my CV", _ => Cv()),
            ["ai"] = new("ai", "how I use AI", _ => Say(_content.Profile.AiNote)),
            ["echo"] = new("echo <text>", "repeat after me", Echo),
            ["date"] = new("date", "today's date and time in South Africa", _ => Date()),
            ["clear"] = new("clear", "clear the screen", _ => ClearScreen()),

            // Shortcuts and easter eggs. Hidden from "help".
            ["?"] = new("?", "", _ => Help(), Hidden: true),
            ["about"] = new("about", "", _ => WhoAmI(), Hidden: true),
            ["ls"] = new("ls", "", _ => ListProjects(), Hidden: true),
            ["cls"] = new("cls", "", _ => ClearScreen(), Hidden: true),
            ["socials"] = new("socials", "", _ => Contact(), Hidden: true),
            ["hello"] = new("hello", "", _ => Say("Hi! Type 'help' to see what I can do.", "accent"), Hidden: true),
            ["hi"] = new("hi", "", _ => Say("Hi! Type 'help' to see what I can do.", "accent"), Hidden: true),
            ["ping"] = new("ping", "", _ => Say("pong (the API is alive and well)", "accent"), Hidden: true),
            ["sudo"] = new("sudo", "", _ => Say("Nice try. You don't have permission for that.", "error"), Hidden: true),
            ["exit"] = new("exit", "", _ => Say("You can't exit a website, but closing the tab works.", "muted"), Hidden: true),
            ["games"] = new("games", "", _ => Say("Halo and Call of Duty, mostly. I'm also teaching myself game development.", "accent"), Hidden: true),
            ["ring"] = new("ring", "", _ => Ring(), Hidden: true),
            ["honest"] = new("honest", "", _ => Say("It ain't much, but it's honest work.", "accent"), Hidden: true),
        };
    }

    /// <summary>Runs whatever the visitor typed and returns the lines to print.</summary>
    public TerminalResult Execute(string? input)
    {
        // "?? """ means: if input is null, use an empty string instead.
        var text = (input ?? "").Trim();

        if (text.Length == 0)
        {
            return new TerminalResult([]);
        }

        if (text.Length > MaxInputLength)
        {
            return Say($"That's too long. Keep it under {MaxInputLength} characters.", "error");
        }

        // Split "project 2" into the command name ("project") and its argument ("2").
        var parts = text.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var name = parts[0];
        var argument = parts.Length > 1 ? parts[1] : "";

        return _commands.TryGetValue(name, out var command)
            ? command.Run(argument)
            : Say($"Command not found: {name}. Type 'help' to see what I can do.", "error");
    }

    /// <summary>Names of the visible commands. The page uses these for Tab-completion.</summary>
    public IEnumerable<string> CommandNames =>
        _commands.Where(pair => !pair.Value.Hidden).Select(pair => pair.Key);

    // ------------------------------------------------------------------
    // The commands
    // ------------------------------------------------------------------

    private TerminalResult Help()
    {
        var lines = new List<TerminalLine> { new("Available commands:", "heading") };

        foreach (var command in _commands.Values.Where(c => !c.Hidden))
        {
            // PadRight lines the descriptions up in a neat column.
            lines.Add(new($"  {command.Usage.PadRight(18)} {command.Description}"));
        }

        lines.Add(new("Tip: ↑ and ↓ scroll through your history, Tab completes a command.", "muted"));
        lines.Add(new("Rumour has it there are a few hidden commands...", "muted"));
        return new TerminalResult(lines);
    }

    private TerminalResult WhoAmI()
    {
        var profile = _content.Profile;
        var lines = new List<TerminalLine> { new($"{profile.Name} · {profile.Role}", "heading") };

        if (!string.IsNullOrEmpty(profile.Availability))
        {
            lines.Add(new(profile.Availability, "muted"));
        }

        lines.AddRange(profile.About.Select(paragraph => new TerminalLine(paragraph)));
        return new TerminalResult(lines);
    }

    private TerminalResult ListProjects()
    {
        var lines = new List<TerminalLine> { new($"Projects ({_content.Projects.Count}):", "heading") };

        foreach (var project in _content.Projects)
        {
            lines.Add(new($"[{project.Number:00}] {project.Title}  ·  {project.Status.Label().ToUpperInvariant()}", "accent"));
            lines.Add(new($"     {project.Summary}"));
        }

        lines.Add(new("Type 'project <number>' for details, e.g. 'project 1'.", "muted"));
        return new TerminalResult(lines);
    }

    private TerminalResult ShowProject(string argument)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            return Say("Which one? Try 'project 1'. Type 'projects' to see the list.", "error");
        }

        // Accept a number ("2"), a slug ("tetris") or part of a title ("pantry").
        var project = int.TryParse(argument, out var number)
            ? _content.Projects.FirstOrDefault(p => p.Number == number)
            : _content.FindProject(argument)
              ?? _content.Projects.FirstOrDefault(p => p.Title.Contains(argument, StringComparison.OrdinalIgnoreCase));

        if (project is null)
        {
            return Say($"No project matches '{argument}'. Type 'projects' to see the list.", "error");
        }

        var lines = new List<TerminalLine>
        {
            new($"[{project.Number:00}] {project.Title}", "heading"),
            new(string.Join(" · ", new[] { project.Status.Label(), project.Year?.ToString(), project.Role }
                                       .Where(part => !string.IsNullOrEmpty(part))), "muted"),
            new($"Tech: {string.Join(", ", project.Tech)}", "accent"),
            new(project.Summary),
        };
        lines.AddRange(project.Highlights.Select(highlight => new TerminalLine($"  • {highlight}")));

        if (project.LiveUrl is not null) lines.Add(new($"→ Live: {project.LiveUrl}", "text", project.LiveUrl));
        if (project.SourceUrl is not null) lines.Add(new($"→ Code: {project.SourceUrl}", "text", project.SourceUrl));
        lines.Add(new($"→ Full write-up: /projects/{project.Slug}", "text", $"/projects/{project.Slug}"));

        return new TerminalResult(lines);
    }

    private TerminalResult Skills()
    {
        var profile = _content.Profile;
        var lines = new List<TerminalLine> { new("Skills:", "heading") };

        foreach (var group in profile.Skills)
        {
            lines.Add(new($"  {group.Title.PadRight(24)} {string.Join(", ", group.Items)}"));
        }

        if (profile.Learning.Count > 0)
        {
            lines.Add(new($"Currently learning: {string.Join(", ", profile.Learning)}", "accent"));
        }

        return new TerminalResult(lines);
    }

    private static TerminalResult Timeline(string heading, List<TimelineEntry> entries)
    {
        var lines = new List<TerminalLine> { new($"{heading}:", "heading") };

        foreach (var entry in entries)
        {
            lines.Add(new($"{entry.Title}", "accent"));
            lines.Add(new($"{entry.Organisation} · {entry.Period}", "muted"));
            lines.AddRange(entry.Points.Select(point => new TerminalLine($"  • {point}")));
        }

        return new TerminalResult(lines);
    }

    private TerminalResult Contact()
    {
        var profile = _content.Profile;
        var lines = new List<TerminalLine>
        {
            new("Comms channels:", "heading"),
            new($"  Email     {profile.Email}", "text", $"mailto:{profile.Email}"),
        };
        lines.AddRange(profile.Socials.Select(social =>
            new TerminalLine($"  {social.Label.PadRight(9)} {social.Url}", "text", social.Url)));
        return new TerminalResult(lines);
    }

    private TerminalResult Cv()
    {
        var cvUrl = _content.Profile.CvUrl;
        if (cvUrl is null)
        {
            return Say("My CV isn't online yet. Type 'contact' and ask me for a copy.", "muted");
        }

        var lines = new List<TerminalLine>
        {
            new("My CV (PDF):", "heading"),
            new($"  → /{cvUrl}", "text", $"/{cvUrl}"),
        };

        // The other versions, e.g. the IT support CV
        foreach (var version in _content.Profile.Cv.Versions.Where(version => version.PdfUrl is not null))
        {
            lines.Add(new($"  → /{version.PdfUrl} ({version.Label} version)", "text", $"/{version.PdfUrl}"));
        }

        lines.Add(new("  → /cv to read it in your browser", "text", "/cv"));
        return new TerminalResult(lines);
    }

    private static TerminalResult Echo(string argument) =>
        argument.Length == 0 ? Say("Usage: echo <text>", "muted") : Say(argument);

    private static TerminalResult Date()
    {
        // South Africa is always UTC+2 (no daylight saving), so a fixed offset is all we need.
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(2));
        return Say(now.ToString("dddd d MMMM yyyy, HH:mm 'SAST'", CultureInfo.InvariantCulture));
    }

    private static TerminalResult ClearScreen() => new([], Clear: true);

    private static TerminalResult Ring() => new(
    [
        new("         .-~~~~~~~~~~~~~~~~~-.", "accent"),
        new("     .-~   .-~~~~~~~~~~~-.    ~-.", "accent"),
        new("    (     (               )     )", "accent"),
        new("     `-.   `-~~~~~~~~~~~-'   .-'", "accent"),
        new("        `-~~~~~~~~~~~~~~~~~-'", "accent"),
        new("A ring for Halo, one of my favourite games.", "muted"),
    ]);

    /// <summary>Shortcut for a reply that's just one line.</summary>
    private static TerminalResult Say(string text, string style = "text") => new([new TerminalLine(text, style)]);
}
