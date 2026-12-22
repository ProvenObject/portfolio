using Portfolio.Web.Models;
using Portfolio.Web.Pages;

namespace Portfolio.Web.Tests;

/// <summary>
/// Tests for the CV page's helper code. "Theory" + "InlineData" runs the same test
/// once for each line of data, so one test method checks several cases.
/// </summary>
public class CvTests
{
    [Theory]
    [InlineData("https://tokelomashiane.com", "tokelomashiane.com")]
    [InlineData("https://www.github.com/ProvenObject/", "github.com/ProvenObject")]
    [InlineData("http://example.com/page", "example.com/page")]
    public void ShortUrl_drops_https_www_and_the_last_slash(string url, string expected)
    {
        Assert.Equal(expected, CvModel.ShortUrl(url));
    }

    [Theory]
    [InlineData("", "Languages,Tools,IT support,Office")]                       // nothing named: order unchanged
    [InlineData("IT support", "IT support,Languages,Tools,Office")]             // one group moves to the front
    [InlineData("Office,IT support", "Office,IT support,Languages,Tools")]      // several, in the order given
    [InlineData("Cooking", "Languages,Tools,IT support,Office")]                // a name that isn't there is ignored
    public void OrderSkills_puts_the_named_groups_first(string first, string expected)
    {
        var skills = new[] { "Languages", "Tools", "IT support", "Office" }
            .Select(title => new SkillGroup { Title = title })
            .ToList();
        var names = first.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

        var ordered = CvModel.OrderSkills(skills, names);

        Assert.Equal(expected, string.Join(",", ordered.Select(group => group.Title)));
    }
}
