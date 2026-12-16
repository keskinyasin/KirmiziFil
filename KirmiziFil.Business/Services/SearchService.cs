using System.Globalization;
using KirmiziFil.Business.Localization;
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
    private static readonly CultureInfo English = new("en-GB");

    /// <summary>Tarihler sitenin diline göre; para birimi her zaman ₺ (tr-TR).</summary>
    private static CultureInfo Dates => ContentLang.IsEnglish ? English : Turkish;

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
        // Dizin dile göre ayrı: EN'de başlık/özet İngilizce (yoksa Türkçe)
        var cacheKey = CacheKey + (ContentLang.IsEnglish ? ":en" : ":tr");

        if (_cache.TryGetValue(cacheKey, out List<Entry>? cached) && cached is not null)
        {
            return cached;
        }

        var entries = await BuildIndexAsync();
        _cache.Set(cacheKey, entries, TimeSpan.FromMinutes(5));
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
            var title = ContentLang.Pick(w.Title, w.TitleEn);
            var summary = ContentLang.Pick(w.Summary, w.SummaryEn);
            var location = ContentLang.PickOptional(w.Location, w.LocationEn);
            var description = SearchText.StripHtml(ContentLang.Pick(w.Description, w.DescriptionEn));

            entries.Add(new Entry
            {
                Kind = isCourse ? SearchKind.Course : SearchKind.Workshop,
                Title = title,
                Url = ActivityKinds.PublicPath(w.Kind, w.Slug),
                Meta = Meta(w.FirstStart, location, w.IsCancelled),
                ImageUrl = w.ImageUrl,
                Date = w.FirstStart,
                IsPast = end is DateTime e && e < now,
                IsCancelled = w.IsCancelled,
                Text = string.IsNullOrWhiteSpace(summary) ? description : summary,
                NTitle = SearchText.Normalize(title),
                NTags = SearchText.Normalize($"{(isCourse ? "kurs course" : "atölye workshop")} {w.Instructor} {w.Location} {location} {OtherTitle(w.Title, title)}"),
                NSummary = SearchText.Normalize(summary),
                NBody = SearchText.Normalize(Cap(description))
            });
        }

        foreach (var ev in await _repository.GetEventsAsync())
        {
            var title = ContentLang.Pick(ev.Title, ev.TitleEn);
            var summary = ContentLang.Pick(ev.Summary, ev.SummaryEn);
            var location = ContentLang.PickOptional(ev.Location, ev.LocationEn);
            var description = SearchText.StripHtml(ContentLang.PickOptional(ev.Description, ev.DescriptionEn));

            entries.Add(new Entry
            {
                Kind = SearchKind.Event,
                Title = title,
                Url = "/etkinlikler/" + ev.Slug,
                Meta = Meta(ev.Start, location, ev.IsCancelled),
                ImageUrl = ev.ImageUrl,
                Date = ev.Start,
                IsPast = (ev.End ?? ev.Start) < now,
                IsCancelled = ev.IsCancelled,
                Text = string.IsNullOrWhiteSpace(summary) ? description : summary,
                NTitle = SearchText.Normalize(title),
                NTags = SearchText.Normalize($"etkinlik event {ev.Category} {ev.Location} {location} {OtherTitle(ev.Title, title)}"),
                NSummary = SearchText.Normalize(summary),
                NBody = SearchText.Normalize(Cap(description))
            });
        }

        foreach (var post in await _repository.GetPostsAsync(now))
        {
            var title = ContentLang.Pick(post.Title, post.TitleEn);
            var summary = ContentLang.Pick(post.Summary, post.SummaryEn);
            var content = SearchText.StripHtml(ContentLang.Pick(post.Content, post.ContentEn));

            entries.Add(new Entry
            {
                Kind = SearchKind.Blog,
                Title = title,
                Url = "/blog/" + post.Slug,
                Meta = $"{post.PublishedAt.ToString("d MMMM yyyy", Dates)} · {post.Category}",
                ImageUrl = post.ImageUrl,
                Date = post.PublishedAt,
                Text = string.IsNullOrWhiteSpace(summary) ? content : summary,
                NTitle = SearchText.Normalize(title),
                NTags = SearchText.Normalize($"blog yazı post {post.Category} {post.Author} {OtherTitle(post.Title, title)}"),
                NSummary = SearchText.Normalize(summary),
                NBody = SearchText.Normalize(Cap(content))
            });
        }

        foreach (var item in await _repository.GetMenuAsync())
        {
            var price = item.Price is decimal p ? p.ToString(p % 1 == 0 ? "C0" : "C2", Turkish) : null;
            var name = ContentLang.Pick(item.Name, item.NameEn);
            var categoryName = ContentLang.Pick(item.CategoryName, item.CategoryNameEn);
            var itemDescription = ContentLang.PickOptional(item.Description, item.DescriptionEn);
            var ingredients = ContentLang.PickOptional(item.Ingredients, item.IngredientsEn);
            var unavailable = ContentLang.IsEnglish ? "Not available today" : "Bugün yok";
            var meta = string.Join(" · ", new[] { categoryName, item.IsAvailable ? price : unavailable }.Where(x => !string.IsNullOrEmpty(x)));
            var text = string.Join(" · ", new[] { itemDescription, ingredients }.Where(x => !string.IsNullOrWhiteSpace(x)));

            entries.Add(new Entry
            {
                Kind = SearchKind.Menu,
                Title = name,
                Url = "/menu#" + MenuText.Anchor(categoryName, item.CategoryId),
                Meta = meta,
                Text = text,
                NTitle = SearchText.Normalize(name),
                NTags = SearchText.Normalize($"menü menu vegan food yemek kafe {item.CategoryName} {categoryName} {OtherTitle(item.Name, name)}"),
                NSummary = SearchText.Normalize(itemDescription),
                NBody = SearchText.Normalize(ingredients)
            });
        }

        foreach (var item in await _repository.GetSecondHandAsync())
        {
            var title = ContentLang.Pick(item.Title, item.TitleEn);
            var description = ContentLang.PickOptional(item.Description, item.DescriptionEn);
            var price = item.Price is decimal p ? p.ToString(p % 1 == 0 ? "C0" : "C2", Turkish) : null;
            var reserved = item.Status == SecondHandStatus.Reserved ? (ContentLang.IsEnglish ? "Reserved" : "Ayırtıldı") : null;

            entries.Add(new Entry
            {
                Kind = SearchKind.SecondHand,
                Title = title,
                Url = "/ikinci-el#urun-" + item.Id,
                Meta = string.Join(" · ", new[] { item.Category, item.Size, price, reserved }.Where(x => !string.IsNullOrWhiteSpace(x))),
                ImageUrl = item.ImageUrl,
                Text = description ?? "",
                NTitle = SearchText.Normalize(title),
                NTags = SearchText.Normalize($"ikinci el second hand {item.Category} {item.Size} {OtherTitle(item.Title, title)}"),
                NSummary = SearchText.Normalize(description)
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
        if (cancelled) parts.Add(ContentLang.IsEnglish ? "Cancelled" : "İptal edildi");
        if (start is DateTime s) parts.Add(s.ToString("d MMMM yyyy, HH:mm", Dates));
        if (!string.IsNullOrWhiteSpace(location)) parts.Add(location!);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    /// <summary>EN dizininde Türkçe başlık da aranabilsin (etiketlere eklenir).</summary>
    private static string OtherTitle(string turkish, string shown) => shown == turkish ? "" : turkish;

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
        new("İkinci El", "/ikinci-el", "İkinci el vitrini: kıyafet, kitap, ev eşyası. Ayırtma, bağış ve takas günleri.",
            "ikinci el second hand vintage kıyafet giysi kitap eşya bağış bağışla takas pazar vitrin"),
        new("Topluluk", "/topluluk", "Gönüllü ol, topluluk grubuna katıl, bültene abone ol ya da destekçi üye ol.",
            "topluluk community katıl gönüllü volunteer üye üyelik destek aidat bağış whatsapp grup telegram"),
        new("Gönüllü ol", "/topluluk/gonullu-ol", "Tamirde, kafede, atölyelerde ve etkinliklerde gönüllü ol. Gönüllü Taahhütnamesi.",
            "gönüllü volunteer gönüllülük başvuru taahhütname yardım"),
        new("Manifesto", "/manifesto", "Kırmızı Fil'in manifestosu: neye inanıyoruz?", "manifesto ilkeler değerler biz kimiz hakkımızda"),
        new("KVKK Aydınlatma Metni", "/kvkk", "Kişisel verilerin nasıl işlendiği, hakların ve başvuru yolu.",
            "kvkk kişisel veri gizlilik aydınlatma metni çerez cookie privacy kullanım şartları"),
        new("Blog", "/blog", "Onarım, sürdürülebilirlik ve topluluktan yazılar.", "blog yazı haber makale"),
        new("Kayıtlarım", "/kayitlarim", "Atölye, kurs ve etkinlik kayıtlarını gör, iptal et, hatırlatma al.",
            "kayıtlarım kayıt iptal hatırlatma bilet rezervasyon"),
        new("Dilek ve öneriler", "/oneriler", "Bize öneri, istek ya da şikâyetini yaz.", "öneri dilek şikayet istek iletişim mesaj geri bildirim"),
        new("Ana sayfa", "/", "Kırmızı Fil: tamir, ikinci el, atölyeler ve Vegan Food.", "kırmızı fil ana sayfa hakkında iletişim adres")
    ];
}
