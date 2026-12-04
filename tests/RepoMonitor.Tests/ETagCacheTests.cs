using RepoMonitor.Core.Http;

namespace RepoMonitor.Tests;

public class ETagCacheTests
{
    [Fact]
    public void Get_UnknownUrl_ReturnsNull()
    {
        var cache = new ETagCache();

        Assert.Null(cache.Get("https://api.github.com/repos/a/b/commits"));
    }

    [Fact]
    public void Save_AndGet_StoresAndOverwritesETag()
    {
        var cache = new ETagCache();
        const string url = "https://api.github.com/repos/a/b/commits";

        cache.Save(url, "W/\"123\"");
        Assert.Equal("W/\"123\"", cache.Get(url));

        cache.Save(url, "W/\"456\"");
        Assert.Equal("W/\"456\"", cache.Get(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Save_NullOrEmptyETag_DoesNotOverwriteExistingValue(string? emptyTag)
    {
        var cache = new ETagCache();
        const string url = "https://api.github.com/repos/a/b/pulls";

        cache.Save(url, "\"abc\"");
        cache.Save(url, emptyTag);

        Assert.Equal("\"abc\"", cache.Get(url));
    }
}
