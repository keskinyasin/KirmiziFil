using System.Globalization;
using System.Text;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class ShareKitService : IShareKitService
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly string[] Colors = ["red", "green", "yellow", "blue"];

    /// <summary>X bağlantıları uzunluğundan bağımsız 23 karakter sayar.</summary>
    private const int XLinkLength = 23;
    private const int XLimit = 280;

    private static readonly Dictionary<string, string> BlogColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Repair"] = "red",
        ["İkinci El"] = "green",
        ["Workshop"] = "yellow",
        ["Kafe"] = "blue"
    };

    private readonly IBlogPostRepository _posts;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;

    public ShareKitService(IBlogPostRepository posts, IWorkshopRepository workshops, IEventRepository events)
    {
        _posts = posts;
        _workshops = workshops;
        _events = events;
    }

    public async Task<ShareKitDto?> GetAsync(ShareTarget target, int id, string baseUrl)
    {
        baseUrl = baseUrl.TrimEnd('/');

        var kit = target switch
        {
            ShareTarget.Blog => await FromBlogAsync(id, baseUrl),
            ShareTarget.Workshop => await FromWorkshopAsync(id, baseUrl),
            _ => await FromEventAsync(id, baseUrl)
        };

        if (kit is null)
        {
            return null;
        }

        var tags = Hashtags(kit);
        kit.InstagramStoryUrl = WithSource(kit.Url, "instagram", "story");
        kit.FacebookUrl = WithSource(kit.Url, "facebook", "social");
        kit.InstagramCaption = InstagramCaption(kit, tags);
        kit.FacebookText = FacebookText(kit, tags);
        kit.XText = XText(kit, tags);
        kit.WhatsAppText = WhatsAppText(kit);

        return kit;
    }

    // ---------------- Kaynaklar ----------------

    private async Task<ShareKitDto?> FromBlogAsync(int id, string baseUrl)
    {
        var p = await _posts.GetByIdAsync(id);

        if (p is null)
        {
            return null;
        }

        return new ShareKitDto
        {
            Target = ShareTarget.Blog,
            Id = p.Id,
            Title = p.Title,
            Summary = p.Summary,
            Label = $"BLOG · {p.Category.ToUpper(Turkish)}",
            Category = p.Category,
            ImageUrl = p.ImageUrl,
            ImageContain = p.ImageContain,
            ImageFocus = p.ImageFocus,
            Color = BlogColors.GetValueOrDefault(p.Category, "red"),
            Url = $"{baseUrl}/blog/{p.Slug}",
            IsLive = p.IsPublished && p.PublishedAt <= DateTime.Now
        };
    }

    private async Task<ShareKitDto?> FromWorkshopAsync(int id, string baseUrl)
    {
        var w = await _workshops.GetByIdAsync(id);

        if (w is null)
        {
            return null;
        }

        var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();
        var first = sessions.FirstOrDefault();
        var confirmed = (await _workshops.GetConfirmedCountsAsync(new[] { id })).GetValueOrDefault(id);

        return new ShareKitDto
        {
            Target = ShareTarget.Workshop,
            Id = w.Id,
            Title = w.Title,
            Summary = w.Summary,
            Label = sessions.Count > 1 ? $"ATÖLYE · {sessions.Count} BULUŞMA" : "ATÖLYE",
            DateLine = first is null ? null : DateLine(first.StartDate, first.EndDate),
            Location = w.Location,
            PriceText = w.Price <= 0 ? "Ücretsiz" : w.Price.ToString("C0", Turkish),
            SpotsText = SpotsText(w.Capacity, confirmed),
            ImageUrl = w.ImageUrl,
            ImageContain = w.ImageContain,
            ImageFocus = w.ImageFocus,
            Color = Colors[Math.Abs(w.Id - 1) % Colors.Length],
            Url = $"{baseUrl}/workshop/{w.Slug}",
            IsLive = w.IsPublished,
            IsCancelled = w.CancelledAt is not null
        };
    }

    private async Task<ShareKitDto?> FromEventAsync(int id, string baseUrl)
    {
        var e = await _events.GetByIdAsync(id);

        if (e is null)
        {
            return null;
        }

        var confirmed = (await _events.GetConfirmedCountsAsync(new[] { id })).GetValueOrDefault(id);

        return new ShareKitDto
        {
            Target = ShareTarget.Event,
            Id = e.Id,
            Title = e.Title,
            Summary = e.Summary,
            Label = string.IsNullOrWhiteSpace(e.Category) ? "ETKİNLİK" : $"ETKİNLİK · {e.Category.ToUpper(Turkish)}",
            Category = e.Category,
            DateLine = DateLine(e.StartDate, e.EndDate),
            Location = e.Location,
            PriceText = e.Price <= 0 ? "Ücretsiz" : e.Price.ToString("C0", Turkish),
            SpotsText = e.Participation switch
            {
                ParticipationType.None => null,
                ParticipationType.Rsvp => "Katılımını bildir",
                _ => SpotsText(e.Capacity, confirmed)
            },
            ImageUrl = e.ImageUrl,
            ImageContain = e.ImageContain,
            ImageFocus = e.ImageFocus,
            Color = Colors[Math.Abs(e.Id - 1) % Colors.Length],
            Url = $"{baseUrl}/etkinlikler/{e.Slug}",
            IsLive = e.IsPublished,
            IsCancelled = e.CancelledAt is not null
        };
    }

    // ---------------- Metinler ----------------

    private static string InstagramCaption(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var sb = new StringBuilder();
        sb.AppendLine(k.Title).AppendLine();

        if (!string.IsNullOrWhiteSpace(k.Summary))
        {
            sb.AppendLine(k.Summary.Trim()).AppendLine();
        }

        AppendDetails(sb, k);

        sb.AppendLine(k.Target == ShareTarget.Blog
            ? "Yazının tamamı profilimizdeki bağlantıda."
            : "Detaylar ve kayıt profilimizdeki bağlantıda.");

        sb.AppendLine().Append(string.Join(" ", tags));
        return sb.ToString().Trim();
    }

    private static string FacebookText(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var sb = new StringBuilder();
        sb.AppendLine(k.Title).AppendLine();

        if (!string.IsNullOrWhiteSpace(k.Summary))
        {
            sb.AppendLine(k.Summary.Trim()).AppendLine();
        }

        AppendDetails(sb, k);

        sb.AppendLine(k.Target == ShareTarget.Blog ? "Yazının tamamı: " + k.FacebookUrl : "Detaylar ve kayıt: " + k.FacebookUrl);
        sb.AppendLine().Append(string.Join(" ", tags.Take(4)));
        return sb.ToString().Trim();
    }

    /// <summary>280 karakteri aşmayacak şekilde: başlık, tarih, kısaltılmış özet, bağlantı, iki etiket.</summary>
    private static string XText(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var url = WithSource(k.Url, "x", "social");
        var head = k.DateLine is null ? k.Title : $"{k.Title} · {k.DateLine}";
        var tail = string.Join(" ", tags.Take(2));

        // satır sonları da birer karakter sayılır
        var budget = XLimit - XLinkLength - head.Length - tail.Length - 6;
        var summary = (k.Summary ?? "").Trim();

        if (budget < 20)
        {
            summary = "";
        }
        else if (summary.Length > budget)
        {
            summary = summary[..(budget - 1)].TrimEnd() + "…";
        }

        var parts = new List<string> { head };

        if (summary.Length > 0)
        {
            parts.Add(summary);
        }

        parts.Add(url);
        parts.Add(tail);

        return string.Join("\n", parts);
    }

    private static string WhatsAppText(ShareKitDto k)
    {
        var url = WithSource(k.Url, "whatsapp", "social");
        var head = k.DateLine is null ? k.Title : $"{k.Title} ({k.DateLine})";
        return $"{head}\n{k.Summary?.Trim()}\n{url}".Trim();
    }

    private static void AppendDetails(StringBuilder sb, ShareKitDto k)
    {
        var any = false;

        if (k.IsCancelled)
        {
            sb.AppendLine("❌ İPTAL EDİLDİ");
            any = true;
        }

        if (k.DateLine is not null) { sb.AppendLine("📅 " + k.DateLine); any = true; }
        if (!string.IsNullOrWhiteSpace(k.Location)) { sb.AppendLine("📍 " + k.Location); any = true; }
        if (k.PriceText is not null) { sb.AppendLine("🎟️ " + k.PriceText); any = true; }
        if (k.SpotsText is not null) { sb.AppendLine("👥 " + k.SpotsText); any = true; }

        if (any)
        {
            sb.AppendLine();
        }
    }

    private static IReadOnlyList<string> Hashtags(ShareKitDto k)
    {
        var tags = new List<string> { "#kırmızıfil" };

        tags.Add(k.Target switch
        {
            ShareTarget.Workshop => "#atölye",
            ShareTarget.Event => "#etkinlik",
            _ => "#blog"
        });

        var category = (k.Category ?? "").Trim();
        var lower = category.ToLower(Turkish);

        if (lower.Contains("repair")) { tags.Add("#repaircafe"); tags.Add("#onarım"); }
        if (lower.Contains("ikinci el")) { tags.Add("#ikinciel"); tags.Add("#döngüselekonomi"); }

        // Kategori adını da etikete çevir (örn. "Film Gösterimi" → #filmgösterimi)
        if (category.Length > 0)
        {
            var tag = "#" + new string(category.ToLower(Turkish).Where(char.IsLetterOrDigit).ToArray());

            if (tag.Length > 2 && !tags.Contains(tag))
            {
                tags.Add(tag);
            }
        }

        tags.Add("#ankara");
        return tags.Distinct().ToList();
    }

    private static string DateLine(DateTime start, DateTime? end)
    {
        var text = start.ToString("d MMMM dddd · HH:mm", Turkish);
        return end is DateTime e && e.Date == start.Date ? $"{text}–{e:HH\\:mm}" : text;
    }

    private static string? SpotsText(int? capacity, int confirmed)
    {
        if (capacity is null)
        {
            return "Kontenjan sınırsız";
        }

        var left = capacity.Value - confirmed;

        return left switch
        {
            <= 0 => "Kontenjan dolu · bekleme listesi açık",
            <= 3 => $"Son {left} yer!",
            _ => $"{capacity} kişilik"
        };
    }

    private static string WithSource(string url, string source, string medium) =>
        $"{url}?utm_source={source}&utm_medium={medium}";
}
