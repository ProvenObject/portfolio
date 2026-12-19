using Portfolio.Web.Services;

namespace Portfolio.Web.Tests;

/// <summary>
/// Helpers that let the tests find the real content files in src/Portfolio.Web.
/// </summary>
internal static class TestData
{
    /// <summary>
    /// Full path to src/Portfolio.Web. The tests run from tests/.../bin/Debug/net10.0,
    /// so we walk up the folders until we find Portfolio.sln (the repository root).
    /// </summary>
    public static string WebProjectFolder { get; } = FindWebProjectFolder();

    public static string DataFolder => Path.Combine(WebProjectFolder, "Data");

    public static string WwwRootFolder => Path.Combine(WebProjectFolder, "wwwroot");

    /// <summary>A ContentService loaded from the real JSON files, shared by all tests (it's read-only).</summary>
    public static ContentService Content { get; } = new(DataFolder);

    private static string FindWebProjectFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Portfolio.sln")))
        {
            folder = folder.Parent;
        }

        if (folder is null)
        {
            throw new DirectoryNotFoundException($"Couldn't find Portfolio.sln above {AppContext.BaseDirectory}");
        }

        return Path.Combine(folder.FullName, "src", "Portfolio.Web");
    }
}
