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
}
