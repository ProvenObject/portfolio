using System.Text.Json.Serialization;

namespace Portfolio.Web.Models;

// Everything about you that appears on the site (apart from projects).
// Loaded from Data/profile.json by ContentService.
//
// The small classes at the bottom of this file are the "pieces" of a profile.
// They live in the same file because they're tiny and only make sense together.

/// <summary>Your details, bio, skills and history.</summary>
public class Profile
{
    public required string Name { get; init; }
    public required string FirstName { get; init; }

    /// <summary>Your job title, e.g. "C# .NET Developer".</summary>
    public required string Role { get; init; }

    /// <summary>The sentence or two under your name at the top of the home page.</summary>
    public required string Headline { get; init; }

    public required string Email { get; init; }

    /// <summary>This site's address, e.g. "https://tokelomashiane.com". Printed on the CV.</summary>
    public string? Website { get; init; }

    /// <summary>The line above your name, e.g. "Open to developer roles".</summary>
    public string Availability { get; init; } = "";

    /// <summary>The description Google shows under your site in search results (about 150 characters).</summary>
    public string SeoDescription { get; init; } = "";

    /// <summary>Optional: your CV as a PDF in wwwroot, e.g. "files/my-cv.pdf". Null hides the download buttons.</summary>
    public string? CvUrl { get; init; }

    /// <summary>Optional: a photo of you in wwwroot, e.g. "img/me.jpg" (square works best). Null shows no photo.</summary>
    public string? Photo { get; init; }

    /// <summary>The paragraphs in the About section.</summary>
    public List<string> About { get; init; } = [];

    /// <summary>How you use AI. Shown in the About section and by the terminal's "ai" command.</summary>
    public string AiNote { get; init; } = "";

    /// <summary>The paragraph in the Contact section.</summary>
    public string ContactBlurb { get; init; } = "";

    public List<SocialLink> Socials { get; init; } = [];

    /// <summary>Skill groups for the About section, e.g. "Languages": C#, Java...</summary>
    public List<SkillGroup> Skills { get; init; } = [];

    /// <summary>What you're learning right now. Shown under your skills.</summary>
    public List<string> Learning { get; init; } = [];

    public List<TimelineEntry> Experience { get; init; } = [];
    public List<TimelineEntry> Education { get; init; } = [];

    /// <summary>Details that only appear on the CV page.</summary>
    public CvDetails Cv { get; init; } = new();

    /// <summary>
    /// The name the CV gets when someone downloads it: "Tokelo-Mashiane-CV.pdf".
    /// [JsonIgnore] because it's worked out from Name, not read from the JSON.
    /// </summary>
    [JsonIgnore]
    public string CvDownloadName => $"{Name.Replace(' ', '-')}-CV.pdf";
}

/// <summary>A link to one of your profiles, e.g. GitHub or LinkedIn.</summary>
public class SocialLink
{
    public required string Label { get; init; }
    public required string Url { get; init; }
}

/// <summary>A named group of skills, e.g. "Languages".</summary>
public class SkillGroup
{
    public required string Title { get; init; }
    public List<string> Items { get; init; } = [];
}

/// <summary>One job or qualification in the Experience section and on the CV.</summary>
public class TimelineEntry
{
    /// <summary>Job title or qualification name.</summary>
    public required string Title { get; init; }

    /// <summary>Company or school.</summary>
    public required string Organisation { get; init; }

    /// <summary>Free text, e.g. "Apr 2025 – present".</summary>
    public required string Period { get; init; }

    /// <summary>Optional website for the organisation.</summary>
    public string? Url { get; init; }

    /// <summary>Bullet points: what you did or achieved.</summary>
    public List<string> Points { get; init; } = [];
}

/// <summary>The parts of the CV that aren't already somewhere else on the site.</summary>
public class CvDetails
{
    /// <summary>A short name for the main CV, e.g. "Developer". Shown on the CV page when there are other versions.</summary>
    public string Label { get; init; } = "Main";

    /// <summary>The short profile paragraph at the top of the CV.</summary>
    public string Summary { get; init; } = "";

    /// <summary>Anything else worth a line: languages you speak, driver's licence, references...</summary>
    public List<string> Extras { get; init; } = [];

    /// <summary>
    /// Other versions of the CV for other kinds of jobs, e.g. IT support. Each one gets its own
    /// page (/cv/it-support) and PDF, with its own job title, profile paragraph and skill order.
    /// </summary>
    public List<CvVersion> Versions { get; init; } = [];
}

/// <summary>Another version of the CV, aimed at a different kind of job.</summary>
public class CvVersion
{
    /// <summary>The end of its address: "it-support" gives /cv/it-support. Lowercase letters, numbers and dashes.</summary>
    public required string Slug { get; init; }

    /// <summary>A short name for it on the CV page and in the Contact section, e.g. "IT support".</summary>
    public required string Label { get; init; }

    /// <summary>The job title under your name on this version, e.g. "IT Support Technician".</summary>
    public required string Role { get; init; }

    /// <summary>The profile paragraph at the top of this version.</summary>
    public required string Summary { get; init; }

    /// <summary>Skill groups to list first, by title, e.g. ["IT support"]. The other groups follow in their usual order.</summary>
    public List<string> SkillsFirst { get; init; } = [];

    /// <summary>Optional: this version as a PDF in wwwroot, made by tools/export-cv.ps1. Null hides its download links.</summary>
    public string? PdfUrl { get; init; }
}
