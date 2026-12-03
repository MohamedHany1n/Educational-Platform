using EducationalPlatform.Web.Services;
using Xunit;

namespace EducationalPlatform.Tests;

public class VideoUrlHelperTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/watch?v=dQw4w9WgXcQ&t=30s", "dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?feature=share&v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    public void YouTubeLinks_BecomeANoCookieEmbed_WithOnlyTheVideoId(string url, string id)
    {
        Assert.Equal($"https://www.youtube-nocookie.com/embed/{id}", VideoUrlHelper.GetEmbedUrl(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://vimeo.com/12345")]
    [InlineData("https://evil.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com.evil.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=short")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ\"onload=\"x")]
    [InlineData("https://www.youtube.com/watch")]
    [InlineData("https://www.youtube.com/results?search_query=x")]
    public void AnythingElse_IsNotEmbedded(string? url)
    {
        Assert.Null(VideoUrlHelper.GetEmbedUrl(url));
    }

    [Theory]
    [InlineData("https://example.com/v", true)]
    [InlineData("http://example.com/v", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    [InlineData("/relative/path", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsHttpUrl_AcceptsOnlyHttpAndHttps(string? url, bool expected)
    {
        Assert.Equal(expected, VideoUrlHelper.IsHttpUrl(url));
    }
}
