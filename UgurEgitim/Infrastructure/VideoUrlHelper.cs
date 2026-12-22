using System.Text.RegularExpressions;

namespace UgurEgitim.Infrastructure
{
    public static class VideoUrlHelper
    {
        private static readonly Regex VideoIdRegex = new(@"^[a-zA-Z0-9_-]{11}$", RegexOptions.Compiled);

        public static string? ToYouTubeEmbedUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            {
                return null;
            }

            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            {
                return null;
            }

            string? videoId = null;
            var host = uri.Host.ToLowerInvariant();

            if (host == "youtu.be")
            {
                videoId = uri.AbsolutePath.Trim('/');
            }
            else if (host.EndsWith("youtube.com"))
            {
                if (uri.AbsolutePath.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase))
                {
                    videoId = uri.AbsolutePath.Substring("/embed/".Length).Trim('/');
                }
                else if (uri.AbsolutePath.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase))
                {
                    videoId = uri.AbsolutePath.Substring("/shorts/".Length).Trim('/');
                }
                else
                {
                    var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var pair in query)
                    {
                        var kv = pair.Split('=', 2);
                        if (kv.Length == 2 && kv[0].Equals("v", StringComparison.OrdinalIgnoreCase))
                        {
                            videoId = Uri.UnescapeDataString(kv[1]);
                            break;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(videoId) && videoId.Contains('/'))
            {
                videoId = videoId.Split('/')[0];
            }

            if (!string.IsNullOrEmpty(videoId) && VideoIdRegex.IsMatch(videoId))
            {
                return $"https://www.youtube.com/embed/{videoId}";
            }

            return null;
        }
    }
}
