using KirmiziFil.Entities;

namespace KirmiziFil.Business.Analytics;

/// <summary>Sayfa yolu, cihaz türü, ziyaretçi kaynağı ve bot tespiti.</summary>
public static class TrafficClassifier
{
    public const string DirectSource = "Doğrudan";
    public const string InternalSource = "Site içi";

    private static readonly string[] BotMarkers =
    {
        "bot", "crawl", "spider", "slurp", "facebookexternalhit", "headless",
        "lighthouse", "preview", "curl", "wget", "python", "monitor"
    };

    private static readonly (string Marker, string Name)[] KnownSources =
    {
        ("google.", "Google"),
        ("bing.com", "Bing"),
        ("yandex.", "Yandex"),
        ("duckduckgo.com", "DuckDuckGo"),
        ("instagram.com", "Instagram"),
        ("facebook.com", "Facebook"),
        ("fb.com", "Facebook"),
        ("t.co", "X"),
        ("x.com", "X"),
        ("twitter.com", "X"),
        ("whatsapp", "WhatsApp"),
        ("linkedin.com", "LinkedIn"),
        ("lnkd.in", "LinkedIn"),
        ("youtube.com", "YouTube"),
        ("tiktok.com", "TikTok"),
        ("t.me", "Telegram")
    };

    /// <summary>Takip edilmeyen yollar (panel, takip uçları).</summary>
    private static readonly string[] ExcludedPrefixes = { "/admin", "/t/" };

    public static bool IsBot(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return true;
        }

        var ua = userAgent.ToLowerInvariant();
        return BotMarkers.Any(ua.Contains);
    }

    /// <summary>Sorgu dizesi ve # kısmı atılmış, küçük harfli yol; geçersizse null.</summary>
    public static string? NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Contains("://"))
        {
            return null;
        }

        var end = path.IndexOfAny(new[] { '?', '#' });
        var clean = (end >= 0 ? path[..end] : path).Trim().ToLowerInvariant();

        if (!clean.StartsWith('/'))
        {
            clean = "/" + clean;
        }

        if (clean.Length > 1)
        {
            clean = clean.TrimEnd('/');
        }

        if (clean.Length > 300 || ExcludedPrefixes.Any(clean.StartsWith))
        {
            return null;
        }

        return clean;
    }

    public static DeviceType DetectDevice(string? userAgent)
    {
        var ua = (userAgent ?? "").ToLowerInvariant();

        if (ua.Contains("ipad") || ua.Contains("tablet") || (ua.Contains("android") && !ua.Contains("mobile")))
        {
            return DeviceType.Tablet;
        }

        if (ua.Contains("mobi") || ua.Contains("iphone") || ua.Contains("android"))
        {
            return DeviceType.Mobile;
        }

        return DeviceType.Desktop;
    }

    public static string DetectSource(string? referrer, string? ownHost, string? utmSource)
    {
        if (!string.IsNullOrWhiteSpace(utmSource))
        {
            var utm = utmSource.Trim().ToLowerInvariant();
            var known = KnownSources.FirstOrDefault(s => s.Name.Equals(utm, StringComparison.OrdinalIgnoreCase));
            return known.Name ?? Truncate(utmSource.Trim(), 60);
        }

        if (string.IsNullOrWhiteSpace(referrer) || !Uri.TryCreate(referrer, UriKind.Absolute, out var uri))
        {
            return DirectSource;
        }

        var host = StripPrefixes(uri.Host.ToLowerInvariant());

        if (!string.IsNullOrEmpty(ownHost) && host == StripPrefixes(ownHost.ToLowerInvariant()))
        {
            return InternalSource;
        }

        foreach (var (marker, name) in KnownSources)
        {
            if (host == marker || host.EndsWith("." + marker) || (marker.EndsWith('.') && host.Contains(marker)))
            {
                return name;
            }
        }

        return Truncate(host, 60);
    }

    private static string StripPrefixes(string host)
    {
        foreach (var prefix in new[] { "www.", "m.", "l.", "lm.", "mobile." })
        {
            if (host.StartsWith(prefix))
            {
                return host[prefix.Length..];
            }
        }

        return host;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
