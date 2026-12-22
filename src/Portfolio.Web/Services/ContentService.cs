using System.Text.Json;
using System.Text.Json.Serialization;
using Portfolio.Web.Models;

namespace Portfolio.Web.Services;

/// <summary>
/// Loads the site's content from <c>Data/profile.json</c> and <c>Data/projects.json</c>
/// and keeps it in memory. Pages ask this class for data instead of reading files themselves.
/// </summary>
/// <remarks>
/// <para>
/// It's registered as a "singleton" in Program.cs: one shared instance for the whole app,
/// created when the app starts. The JSON is read once, so the site stays fast.
/// </para>
/// <para>
/// Edited a JSON file? Restart the app to see the change.
/// <c>dotnet watch</c> notices the edit but doesn't restart by itself: press Ctrl+R in its terminal.
/// </para>
/// </remarks>
public class ContentService
{
    // Settings for System.Text.Json, the JSON library built into .NET.
    // "static readonly" = one shared copy, created once and never replaced.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,             // "title" in JSON fills Title in C#
        ReadCommentHandling = JsonCommentHandling.Skip, // allow // comments in the JSON files
        AllowTrailingCommas = true,                     // a stray comma at the end of a list won't break the site
        Converters = { new JsonStringEnumConverter() }  // "status": "Live" becomes ProjectStatus.Live
    };

    /// <summary>Your details, bio, skills and history.</summary>
    public Profile Profile { get; }

    /// <summary>All projects, in the same order as projects.json.</summary>
    public IReadOnlyList<Project> Projects { get; }

    /// <param name="dataFolder">The folder that holds profile.json and projects.json.</param>
    public ContentService(string dataFolder)
    {
        Profile = LoadJson<Profile>(Path.Combine(dataFolder, "profile.json"));
        CheckCvVersions(Profile.Cv.Versions);

        var projects = LoadJson<List<Project>>(Path.Combine(dataFolder, "projects.json"));
        CheckProjects(projects);

        // Number the projects 1, 2, 3... in file order. The terminal shows the numbers
        // ("project 2"), and the cards use them to pick a cover colour.
        for (var i = 0; i < projects.Count; i++)
        {
            projects[i].Number = i + 1;
        }

        Projects = projects;
    }

    /// <summary>The projects marked "featured": true. These appear on the home page.</summary>
    public IEnumerable<Project> FeaturedProjects => Projects.Where(project => project.Featured);

    /// <summary>Finds a project by its slug. Returns null if there isn't one.</summary>
    public Project? FindProject(string? slug) =>
        Projects.FirstOrDefault(project => string.Equals(project.Slug, slug, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every technology used across all projects, A to Z, without duplicates.</summary>
    public IReadOnlyList<string> AllTech() =>
        Projects.SelectMany(project => project.Tech)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();

    /// <summary>Projects that use the given technology. No technology given = all projects.</summary>
    public IEnumerable<Project> ProjectsUsing(string? tech) =>
        string.IsNullOrWhiteSpace(tech)
            ? Projects
            : Projects.Where(project => project.Tech.Contains(tech, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Reads a JSON file and turns it into an object of type <typeparamref name="T"/>.
    /// The &lt;T&gt; makes this a "generic" method: one method that works for any type.
    /// </summary>
    private static T LoadJson<T>(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Content file not found: {path}", path);
        }

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonOptions)
                   ?? throw new InvalidDataException($"{Path.GetFileName(path)} is empty.");
        }
        catch (JsonException ex)
        {
            // Wrap the error so the message names the file. JsonException already includes
            // the line number, so together they point you straight at the problem.
            throw new InvalidDataException($"{Path.GetFileName(path)} has a mistake in it: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Catches common mistakes in projects.json at startup, instead of letting them
    /// show up later as broken links.
    /// </summary>
    private static void CheckProjects(List<Project> projects)
    {
        foreach (var project in projects)
        {
            if (!IsValidSlug(project.Slug))
            {
                throw new InvalidDataException(
                    $"projects.json: the slug '{project.Slug}' is not valid. " +
                    "Use lowercase letters, numbers and dashes, e.g. \"my-cool-app\".");
            }
        }

        // GroupBy puts projects with the same slug together; any group bigger than 1 is a duplicate.
        var duplicate = projects.GroupBy(project => project.Slug, StringComparer.OrdinalIgnoreCase)
                                .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException(
                $"projects.json: two projects use the slug '{duplicate.Key}'. Every slug must be unique.");
        }
    }

    /// <summary>The same checks for the other versions of the CV in profile.json, whose slugs are page addresses too.</summary>
    private static void CheckCvVersions(List<CvVersion> versions)
    {
        foreach (var version in versions)
        {
            if (!IsValidSlug(version.Slug))
            {
                throw new InvalidDataException(
                    $"profile.json: the CV version slug '{version.Slug}' is not valid. " +
                    "Use lowercase letters, numbers and dashes, e.g. \"it-support\".");
            }
        }

        var duplicate = versions.GroupBy(version => version.Slug, StringComparer.OrdinalIgnoreCase)
                                .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException(
                $"profile.json: two CV versions use the slug '{duplicate.Key}'. Every slug must be unique.");
        }
    }

    /// <summary>
    /// A valid slug looks like "my-cool-app": lowercase letters and digits,
    /// with single dashes between words.
    /// </summary>
    private static bool IsValidSlug(string slug) =>
        slug.Length > 0
        && slug.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')
        && !slug.StartsWith('-')
        && !slug.EndsWith('-')
        && !slug.Contains("--");
}
