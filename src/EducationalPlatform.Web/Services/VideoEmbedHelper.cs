using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace EducationalPlatform.Web.Services;

/// <summary>
/// Turns a teacher's video link into a safe player URL.
/// Only YouTube and Vimeo are embedded, and the player URL is rebuilt from the extracted video id,
/// so a teacher-supplied link can never put an arbitrary address inside an iframe.
/// </summary>
public static class VideoEmbedHelper
{
    private static readonly Regex YouTubeId = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    private static readonly Regex VimeoId = new("^[0-9]{1,12}$", RegexOptions.Compiled);

    public static string? GetEmbedUrl(string? videoUrl)
    {
        if (string.IsNullOrWhiteSpace(videoUrl)) return null;
        if (!Uri.TryCreate(videoUrl.Trim(), UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        // ---------- YouTube ----------
        if (host is "youtube.com" or "m.youtube.com" or "youtube-nocookie.com")
        {
            string? id = null;

            if (segments.Length >= 1 && segments[0] == "watch")
            {
                var query = QueryHelpers.ParseQuery(uri.Query);
                id = query.TryGetValue("v", out var v) ? v.ToString() : null;
            }
            else if (segments.Length >= 2 && segments[0] is "embed" or "shorts" or "live" or "v")
            {
                id = segments[1];
            }

            return id != null && YouTubeId.IsMatch(id)
                ? $"https://www.youtube-nocookie.com/embed/{id}"
                : null;
        }

        if (host == "youtu.be")
        {
            var id = segments.Length >= 1 ? segments[0] : null;
            return id != null && YouTubeId.IsMatch(id)
                ? $"https://www.youtube-nocookie.com/embed/{id}"
                : null;
        }

        // ---------- Vimeo ----------
        if (host == "vimeo.com" || host == "player.vimeo.com")
        {
            // vimeo.com/123456789  or  player.vimeo.com/video/123456789
            var id = segments.LastOrDefault(s => VimeoId.IsMatch(s));
            return id != null ? $"https://player.vimeo.com/video/{id}" : null;
        }

        return null;
    }
}
