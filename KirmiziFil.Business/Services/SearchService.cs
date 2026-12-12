using System.Globalization;
using KirmiziFil.Business.Search;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Site içi arama: yayındaki atölye, kurs, etkinlik, blog yazısı, menü ve sabit sayfalar.
/// Türkçe harflere ve büyük/küçük harfe duyarsız; içerik 5 dakikalığına bellekte tutulur.
/// </summary>
public interface ISearchService
{
    /// <param name="perGroup">Her türden en fazla kaç sonuç.</param>
    Task<SearchResultDto> SearchAsync(string? query, int perGroup = 20);

    /// <summary>Arama kutusunda yazarken: en iyi birkaç sonuç.</summary>
    Task<List<SearchSuggestionDto>> SuggestAsync(string? query, int take = 6);

    /// <summary>Aramayı istatistik için kaydeder (kişisel veri yok).</summary>
    Task LogAsync(string query, int resultCount);

    Task<SearchStatsDto> GetStatsAsync(int days);
}

public class SearchService : ISearchService
{
    private const string CacheKey = "site-search-index";
    private const int MinQueryLength = 2;
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly ISearchRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SearchService> _logger;

    public SearchService(ISearchRepository repository, IMemoryCache cache, ILogger<SearchService> logger)
    {
        _repository = repository;
        _cache = cache;
        _logger = logger;
    }

    /// <summary>Aranabilir tek kayıt. N* alanlar normalize edilmiş hâlleridir.</summary>
    private sealed class Entry
    {
        public SearchKind Kind { get; init; }
        public string Title { get; init; } = "";
        public string Url { get; init; } = "";
        public string? Meta { get; init; }
        public string? ImageUrl { get; init; }
        public DateTime? Date { get; init; }
        public bool IsPast { get; init; }
        public bool IsCancelled { get; init; }

        /// <summary>Sonuçta gösterilecek açıklama (özet ya da metin).</summary>
        public string Text { get; init; } = "";

        public string NTitle { get; init; } = "";
        public string NTags { get; init; } = "";
        public string NSummary { get; init; } = "";
        public string NBody { get; init; } = "";
    }

    public async Task<SearchResultDto> SearchAsync(string? query, int perGroup = 20)
    {
        var result = new SearchResultDto { Query = (query ?? "").Trim() };
        var hits = await FindAsync(query);

        result.Groups = hits
            .GroupBy(h => h.Kind)
            .Select(g => new SearchGroupDto { Kind = g.Key, Hits = Order(g).Take(perGroup).ToList() })
            .OrderByDescending(g => g.Hits.Max(h => h.Score))
            .ToList();

        return result;
    }

    public async Task<List<SearchSuggestionDto>> SuggestAsync(string? query, int take = 6)
    {
        var hits = await FindAsync(query);

        return hits
            .OrderByDescending(h => h.Score - (h.IsPast ? 2 : 0))
            .Take(take)
            .Select(h => new SearchSuggestionDto(h.Title, h.KindLabel, h.Url, h.Meta))
            .ToList();
    }

    public async Task LogAsync(string query, int resultCount)
    {
        var term = SearchText.ForLog(query);

        if (term.Length < MinQueryLength)
        {
            return;
        }

        try
        {
            _repository.Add(new SearchLog { Term = term, ResultCount = resultCount, CreatedAt = DateTime.Now });
            await _repository.SaveAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Arama kaydedilemedi.");
        }
    }

    public async Task<SearchStatsDto> GetStatsAsync(int days)
    {
        var rows = await _repository.GetTermsAsync(DateTime.Today.AddDays(-(days - 1)));

        return new SearchStatsDto
        {
            Total = rows.Sum(r => r.Count),
            Top = rows.Take(15).Select(r => new SearchTermStatDto(r.Term, r.Count)).ToList(),
            NoResult = rows.Where(r => r.NoResultCount > 0)
                .OrderByDescending(r => r.NoResultCount)
                .Take(15)
                .Select(r => new SearchTermStatDto(r.Term, r.NoResultCount))
                .ToList()
        };
    }

    // ---------------- Arama ----------------

    private async Task<List<SearchHitDto>> FindAsync(string? query)
    {
        var tokens = SearchText.Tokens(query);

        if (tokens.Count == 0 || tokens.Sum(t => t.Length) < MinQueryLength)
        {
            return new List<SearchHitDto>();
        }

        var variants = tokens.ToDictionary(t => t, SearchText.Variants);
        var needles = tokens.Concat(variants.SelectMany(v => v.Value)).Distinct().ToList();
        var entries = await GetIndexAsync();
        var hits = new List<SearchHitDto>();

        foreach (var entry in entries)
        {
            var score = 0.0;
            var all = true;

            foreach (var token in tokens)
            {
                var tokenScore = Score(entry, token);

                if (tokenScore == 0)
                {
                    tokenScore = variants[token].Select(v => Score(entry, v)).DefaultIfEmpty(0).Max() * 0.7;
                }

                if (tokenScore == 0)
                {
                    all = false;
                    break;
                }

                score += tokenScore;
            }

            if (!all)
            {
                continue;
            }

            // Başlık tamamen aranan ifadeyse en üste
            var phrase = string.Join(' ', tokens);
            if (Collapse(entry.NTitle) == phrase) score += 20;
            else if (entry.NTitle.Contains(phrase, StringComparison.Ordinal)) score += 6;

            if (entry.Kind is SearchKind.Workshop or SearchKind.Course or SearchKind.Event)
            {
                score += entry.IsPast || entry.IsCancelled ? -3 : 3;
            }

            hits.Add(new SearchHitDto
            {
                Kind = entry.Kind,
                Title = entry.Title,
                TitleParts = SearchText.Highlight(entry.Title, needles),
                Url = entry.Url,
                Snippet = SearchText.Highlight(SearchText.Excerpt(entry.Text, needles), needles),
                Meta = entry.Meta,
                ImageUrl = entry.ImageUrl,
                IsPast = entry.IsPast,
                IsCancelled = entry.IsCancelled,
                Score = score
            });
        }

        return hits;
    }

    /// <summary>Kelimenin bu kayıtta geçtiği alanlara göre puanı (geçmiyorsa 0).</summary>
    private static double Score(Entry e, string token)
    {
        return Field(e.NTitle, token, 10) + Field(e.NTags, token, 4) + Field(e.NSummary, token, 3) + Field(e.NBody, token, 1);
    }

    private static double Field(string text, string token, double weight)
    {
        var index = text.IndexOf(token, StringComparison.Ordinal);

        if (index < 0)
        {
            return 0;
        }

        // Kelime başında geçiyorsa daha değerli ("seramik" araması "seramik"te, "keramik"ten önce)
        var atWordStart = index == 0 || text[index - 1] == ' ';
        return atWordStart ? weight : weight * 0.5;
    }

    private static string Collapse(string text) => string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Gruptaki sıra: yaklaşanlar önce (en yakın tarih), sonra geçmişler (en yeni); diğerlerinde puan.</summary>
    private static IEnumerable<SearchHitDto> Order(IGrouping<SearchKind, SearchHitDto> group)
    {
        return group.Key is SearchKind.Workshop or SearchKind.Course or SearchKind.Event
            ? group.OrderBy(h => h.IsPast || h.IsCancelled).ThenByDescending(h => h.Score)
            : group.OrderByDescending(h => h.Score);
    }

    // ---------------- Dizin ----------------

    private async Task<List<Entry>> GetIndexAsync()
    {
        if (_cache.TryGetValue(CacheKey, out List<Entry>? cached) && cached is not null)
        {
            return cached;
        }

        var entries = await BuildIndexAsync();
        _cache.Set(CacheKey, entries, TimeSpan.FromMinutes(5));
        return entries;
    }

    private async Task<List<Entry>> BuildIndexAsync()
    {
        var now = DateTime.Now;
        var entries = new List<Entry>();

        foreach (var w in await _repository.GetWorkshopsAsync())
        {
            var isCourse = w.Kind == WorkshopKind.Course;
            var end = w.LastEnd ?? w.FirstStart;
            var description = SearchText.StripHtml(w.Description);

            entries.Add(new Entry
            {
                Kind = isCourse ? SearchKind.Course : SearchKind.Workshop,
                Title = w.Title,
                Url = ActivityKinds.PublicPath(w.Kind, w.Slug),
                Meta = Meta(w.FirstStart, w.Location, w.IsCancelled),
                ImageUrl = w.ImageUrl,
                Date = w.FirstStart,
                IsPast = end is DateTime e && e < now,
                IsCancelled = w.IsCancelled,
                Text = string.IsNullOrWhiteSpace(w.Summary) ? description : w.Summary,
                NTitle = SearchText.Normalize(w.Title),
                NTags = SearchText.Normalize($"{(isCourse ? "kurs" : "atölye workshop")} {w.Instructor} {w.Location}"),
                NSummary = SearchText.Normalize(w.Summary),
                NBody = SearchText.Normalize(Cap(description))
            });
        }

        foreach (var ev in await _repository.GetEventsAsync())
        {
            var description = SearchText.StripHtml(ev.Description);

            entries.Add(new Entry
            {
                Kind = SearchKind.Event,
                Title = ev.Title,
                Url = "/etkinlikler/" + ev.Slug,
                Meta = Meta(ev.Start, ev.Location, ev.IsCancelled),
                ImageUrl = ev.ImageUrl,
                Date = ev.Start,
                IsPast = (ev.End ?? ev.Start) < now,
                IsCancelled = ev.IsCancelled,
                Text = string.IsNullOrWhiteSpace(ev.Summary) ? description : ev.Summary,
                NTitle = SearchText.Normalize(ev.Title),
                NTags = SearchText.Normalize($"etkinlik {ev.Category} {ev.Location}"),
                NSummary = SearchText.Normalize(ev.Summary),
                NBody = SearchText.Normalize(Cap(description))
            });
        }

        foreach (var post in await _repository.GetPostsAsync(now))
        {
            var content = SearchText.StripHtml(post.Content);

            entries.Add(new Entry
            {
                Kind = SearchKind.Blog,
                Title = post.Title,
                Url = "/blog/" + post.Slug,
                Meta = $"{post.PublishedAt.ToString("d MMMM yyyy", Turkish)} · {post.Category}",
                ImageUrl = post.ImageUrl,
                Date = post.PublishedAt,
                Text = string.IsNullOrWhiteSpace(post.Summary) ? content : post.Summary,
                NTitle = SearchText.Normalize(post.Title),
                NTags = SearchText.Normalize($"blog yazı {post.Category} {post.Author}"),
                NSummary = SearchText.Normalize(post.Summary),
                NBody = SearchText.Normalize(Cap(content))
            });
        }

        foreach (var item in await _repository.GetMenuAsync())
        {
            var price = item.Price is decimal p ? p.ToString(p % 1 == 0 ? "C0" : "C2", Turkish) : null;
            var meta = string.Join(" · ", new[] { item.CategoryName, item.IsAvailable ? price : "Bugün yok" }.Where(x => !string.IsNullOrEmpty(x)));
            var text = string.Join(" · ", new[] { item.Description, item.Ingredients }.Where(x => !string.IsNullOrWhiteSpace(x)));

            entries.Add(new Entry
            {
                Kind = SearchKind.Menu,
                Title = item.Name,
                Url = "/menu#" + MenuText.Anchor(item.CategoryName, item.CategoryId),
                Meta = meta,
                Text = text,
                NTitle = SearchText.Normalize(item.Name),
                NTags = SearchText.Normalize($"menü vegan food yemek kafe {item.CategoryName}"),
                NSummary = SearchText.Normalize(item.Description),
                NBody = SearchText.Normalize(item.Ingredients)
            });
        }

        foreach (var page in SitePages)
        {
            entries.Add(new Entry
            {
                Kind = SearchKind.Page,
                Title = page.Title,
                Url = page.Url,
                Text = page.Description,
                NTitle = SearchText.Normalize(page.Title),
                NTags = SearchText.Normalize(page.Keywords),
                NSummary = SearchText.Normalize(page.Description)
            });
        }

        return entries;
    }

    private static string? Meta(DateTime? start, string? location, bool cancelled)
    {
        var parts = new List<string>();
        if (cancelled) parts.Add("İptal edildi");
        if (start is DateTime s) parts.Add(s.ToString("d MMMM yyyy, HH:mm", Turkish));
        if (!string.IsNullOrWhiteSpace(location)) parts.Add(location!);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static string Cap(string text) => text.Length > 6000 ? text[..6000] : text;

    private sealed record SitePage(string Title, string Url, string Description, string Keywords);

    /// <summary>Sitedeki sabit sayfalar ve onları bulduracak kelimeler.</summary>
    private static readonly SitePage[] SitePages =
    [
        new("Tamir", "/tamir", "Bozulan eşyanı getir, gönüllülerle birlikte onaralım. Onarım başvurusu yap.",
            "repair onarım tamir tamirci tamir kafe bozuk elektronik dikiş bisiklet başvuru"),
        new("Atölyeler", "/atolyeler", "Yaklaşan atölyeler ve kayıt.", "atölye workshop etkinlik kayıt el işi"),
        new("Kurslar", "/kurslar", "Çok haftalık kurslar, ders programı ve katılım sertifikası.", "kurs ders eğitim sertifika program"),
        new("Etkinlikler", "/etkinlikler", "Yaklaşan etkinlikler: buluşmalar, pazarlar, gösterimler.", "etkinlik pazar buluşma konser gösterim"),
        new("Takvim", "/takvim", "Bu ay neler var? Atölye, kurs ve etkinlikler gün gün. Google Takvim'e abone ol.",
            "takvim program ajanda tarih bu hafta bu ay google takvim abone"),
        new("Vegan menü", "/menu", "Vegan Food: bitkisel menümüz; çorbalar, salatalar, ana yemekler, tatlılar, içecekler.",
            "menü vegan food bitkisel yemek kafe fiyat çorba salata tatlı içecek kahve çay alerjen"),
        new("Blog", "/blog", "Onarım, sürdürülebilirlik ve topluluktan yazılar.", "blog yazı haber makale"),
        new("Kayıtlarım", "/kayitlarim", "Atölye, kurs ve etkinlik kayıtlarını gör, iptal et, hatırlatma al.",
            "kayıtlarım kayıt iptal hatırlatma bilet rezervasyon"),
        new("Dilek ve öneriler", "/oneriler", "Bize öneri, istek ya da şikâyetini yaz.", "öneri dilek şikayet istek iletişim mesaj geri bildirim"),
        new("Ana sayfa", "/", "Kırmızı Fil: tamir, ikinci el, atölyeler ve Vegan Food.", "kırmızı fil ana sayfa hakkında iletişim adres")
    ];
}
