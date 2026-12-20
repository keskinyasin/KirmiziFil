namespace KirmiziFil.Dto;

public class BlogPostDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";

    /// <summary>Başlık satırlarıyla (sitede alt satıra geçilir); satır başı yoksa Title.</summary>
    public string DisplayTitle
    {
        get => string.IsNullOrEmpty(_displayTitle) ? Title : _displayTitle;
        set => _displayTitle = value;
    }

    private string? _displayTitle;
    public string Slug { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";
    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe gösteriliyor.</summary>
    public bool IsTurkishOnly { get; set; }
}
