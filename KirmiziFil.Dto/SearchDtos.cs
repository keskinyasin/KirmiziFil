namespace KirmiziFil.Dto;

/// <summary>Arama sonucunun türü.</summary>
public enum SearchKind
{
    Workshop,
    Course,
    Event,
    Blog,
    Menu,
    SecondHand,
    Page
}

public static class SearchKinds
{
    /// <summary>Grup başlığı: "Atölyeler".</summary>
    public static string GroupName(SearchKind kind) => kind switch
    {
        SearchKind.Workshop => "Atölyeler",
        SearchKind.Course => "Kurslar",
        SearchKind.Event => "Etkinlikler",
        SearchKind.Blog => "Blog yazıları",
        SearchKind.Menu => "Vegan menü",
        SearchKind.SecondHand => "İkinci el",
        _ => "Sayfalar"
    };

    /// <summary>Tekil etiket: "Atölye".</summary>
    public static string Label(SearchKind kind) => kind switch
    {
        SearchKind.Workshop => "Atölye",
        SearchKind.Course => "Kurs",
        SearchKind.Event => "Etkinlik",
        SearchKind.Blog => "Blog",
        SearchKind.Menu => "Menü",
        SearchKind.SecondHand => "İkinci el",
        _ => "Sayfa"
    };

    public static string Slug(SearchKind kind) => kind switch
    {
        SearchKind.Workshop => "atolye",
        SearchKind.Course => "kurs",
        SearchKind.Event => "etkinlik",
        SearchKind.Blog => "blog",
        SearchKind.Menu => "menu",
        SearchKind.SecondHand => "ikinci-el",
        _ => "sayfa"
    };
}

/// <summary>Metnin bir parçası; Match true ise aranan kelimeyle eşleşen kısım (vurgulanır).</summary>
public sealed record TextPart(string Text, bool Match);

public class SearchHitDto
{
    public SearchKind Kind { get; set; }
    public string Title { get; set; } = "";
    public List<TextPart> TitleParts { get; set; } = new();
    public string Url { get; set; } = "";
    public List<TextPart> Snippet { get; set; } = new();

    /// <summary>Tarih, yer, fiyat gibi kısa bilgi.</summary>
    public string? Meta { get; set; }

    public string? ImageUrl { get; set; }
    public bool IsPast { get; set; }
    public bool IsCancelled { get; set; }
    public double Score { get; set; }

    public string KindLabel => SearchKinds.Label(Kind);
    public string KindSlug => SearchKinds.Slug(Kind);
}

public class SearchGroupDto
{
    public SearchKind Kind { get; set; }
    public List<SearchHitDto> Hits { get; set; } = new();
    public string Name => SearchKinds.GroupName(Kind);
    public string Slug => SearchKinds.Slug(Kind);
}

public class SearchResultDto
{
    public string Query { get; set; } = "";
    public List<SearchGroupDto> Groups { get; set; } = new();
    public int Total => Groups.Sum(g => g.Hits.Count);
}

/// <summary>Arama kutusunda yazarken çıkan öneri.</summary>
public sealed record SearchSuggestionDto(string Title, string Kind, string Url, string? Meta);

public sealed record SearchTermStatDto(string Term, int Count);

public class SearchStatsDto
{
    public int Total { get; set; }
    public List<SearchTermStatDto> Top { get; set; } = new();
    public List<SearchTermStatDto> NoResult { get; set; } = new();
}
