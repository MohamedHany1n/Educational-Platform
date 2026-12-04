using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace EducationalPlatform.Web.Services;

public static class VideoUrlHelper
{
    private static readonly Regex YouTubeId = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

    /// <summary>True for an absolute http or https address (the only kinds a lesson link may use).</summary>
    public static bool IsHttpUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// Turns a YouTube link into a privacy-friendly embed address.
    /// Returns null for any other link, so the page shows a normal "open video" link instead.
    /// Only the 11-character video id is copied, so nothing else from the teacher's link reaches the iframe.
    /// </summary>
    public static string? GetEmbedUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;

        var host = uri.Host.ToLowerInvariant();
        string? id = null;

        if (host == "youtu.be")
        {
            id = uri.AbsolutePath.Trim('/').Split('/')[0];
        }
        else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
        {
            if (uri.AbsolutePath == "/watch")
            {
                if (QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var v))
                    id = v.ToString();
            }
            else
            {
                var parts = uri.AbsolutePath.Trim('/').Split('/');
                if (parts.Length >= 2 && parts[0] is "embed" or "shorts" or "live")
                    id = parts[1];
            }
        }

        return id != null && YouTubeId.IsMatch(id)
            ? $"https://www.youtube-nocookie.com/embed/{id}"
            : null;
    }
}
