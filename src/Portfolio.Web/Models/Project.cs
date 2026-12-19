using System.Text.Json.Serialization;

namespace Portfolio.Web.Models;

/// <summary>
/// One project shown on the site.
/// Every object inside <c>Data/projects.json</c> becomes one of these when the app starts
/// (turning JSON text into C# objects is called "deserialization").
/// </summary>
/// <remarks>
/// The property names match the keys in the JSON file (upper/lower case doesn't matter).
/// To add a new field: add a property here, add the key to projects.json,
/// then show it in a page, e.g. Pages/Projects/Details.cshtml.
/// </remarks>
public class Project
{
    // "required" = the JSON MUST contain this key, or the site refuses to start and tells you why.
    // "init"     = the value can only be set while the object is being created, never changed later.

    /// <summary>
    /// Short, URL-friendly id: lowercase letters, numbers and dashes only.
    /// Example: "tetris" gives the page /projects/tetris.
    /// </summary>
    public required string Slug { get; init; }

    public required string Title { get; init; }

    /// <summary>One or two sentences. Shown on the project card.</summary>
    public required string Summary { get; init; }

    /// <summary>The longer write-up on the details page. Each string is one paragraph.</summary>
    public List<string> Description { get; init; } = [];

    /// <summary>Bullet points: the main features, or what you built.</summary>
    public List<string> Highlights { get; init; } = [];

    /// <summary>Bullet points: what the project taught you. Recruiters like this part.</summary>
    public List<string> Learned { get; init; } = [];

    /// <summary>Technologies used, e.g. ["C#", "ASP.NET Core"]. Also powers the filter on /projects.</summary>
    public List<string> Tech { get; init; } = [];

    /// <summary>Live, Complete or InProgress. In the JSON write it as text: "status": "Live".</summary>
    public ProjectStatus Status { get; init; } = ProjectStatus.Complete;

    /// <summary>Optional: "Solo project", "Team of 6", "Client project"...</summary>
    public string? Role { get; init; }

    /// <summary>Optional: the year you built it. Leave it out if you're not sure.</summary>
    public int? Year { get; init; }

    /// <summary>true = also show this project on the home page.</summary>
    public bool Featured { get; init; }

    /// <summary>Optional screenshot, as a path inside wwwroot, e.g. "img/projects/my-app.jpg".</summary>
    public string? Image { get; init; }

    /// <summary>Optional link to the live site or demo.</summary>
    public string? LiveUrl { get; init; }

    /// <summary>Optional link to the source code (usually GitHub).</summary>
    public string? SourceUrl { get; init; }

    // ----- Calculated values (not read from JSON) -----

    /// <summary>
    /// Position in projects.json, starting at 1. Set by ContentService after loading.
    /// [JsonIgnore] tells the JSON reader to skip this property.
    /// </summary>
    [JsonIgnore]
    public int Number { get; internal set; }

    /// <summary>
    /// Up to two letters for the placeholder cover when there's no screenshot.
    /// "Smart Pantry Manager" becomes "SP", "Tetris in Java Swing" becomes "TJ".
    /// </summary>
    [JsonIgnore]
    public string Initials => string.Concat(
        Title.Split(' ', StringSplitOptions.RemoveEmptyEntries)
             .Where(word => char.IsLetterOrDigit(word[0]) && !SmallWords.Contains(word))
             .Take(2)
             .Select(word => char.ToUpperInvariant(word[0])));

    /// <summary>
    /// Which of the four placeholder colours (1 to 4) this project's cover uses.
    /// % is "remainder after dividing", so projects 1, 5, 9... get colour 1, projects 2, 6, 10... get colour 2.
    /// </summary>
    [JsonIgnore]
    public int CoverColour => (Number - 1) % 4 + 1;

    // Little words we skip when making initials. A HashSet makes "Contains" checks fast.
    private static readonly HashSet<string> SmallWords =
        new(StringComparer.OrdinalIgnoreCase) { "a", "an", "and", "in", "of", "on", "the", "for", "with" };
}

/// <summary>Where a project is at.</summary>
public enum ProjectStatus
{
    InProgress,
    Complete,
    Live
}

/// <summary>
/// Extension methods: they let us write <c>project.Status.Label()</c>
/// as if Label() were built into the enum.
/// </summary>
public static class ProjectStatusExtensions
{
    /// <summary>Human-friendly text for the badge.</summary>
    public static string Label(this ProjectStatus status) => status switch
    {
        ProjectStatus.Live => "Live",
        ProjectStatus.InProgress => "In progress",
        _ => "Complete"
    };

    /// <summary>CSS class that colours the status label (see ".status" in wwwroot/css/site.css).</summary>
    public static string CssClass(this ProjectStatus status) => status switch
    {
        ProjectStatus.Live => "status--live",
        ProjectStatus.InProgress => "status--progress",
        _ => "status--complete"
    };
}
