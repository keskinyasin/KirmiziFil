namespace KirmiziFil.Entities;

public class BlogPost : BaseEntity, IReviewable, IHasCoverImage
{
    public string Title { get; set; } = "";

    /// <summary>Başlığın satırlı hali (panelde Enter ile bölündüyse, örn. "…:\n4 Haftalık…"); yoksa null. Title tek satırdır.</summary>
    public string? DisplayTitle { get; set; }

    public string Slug { get; set; } = "";

    public string Summary { get; set; } = "";

    public string Content { get; set; } = "";

    // ---- İngilizce (sitede EN seçilince; boşsa Türkçesi görünür)

    public string? TitleEn { get; set; }

    public string? SummaryEn { get; set; }

    public string? ContentEn { get; set; }

    public string Category { get; set; } = "";

    public string Author { get; set; } = "";

    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur" (bkz. IHasCoverImage).</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    public DateTime? PublishedAt { get; set; }

    public bool IsPublished { get; set; }

    /// <summary>
    /// Yayında olmayan yazının onay durumu. Editörler yazıyı onaya gönderir,
    /// yönetici onaylayıp yayınlar ya da düzeltme ister. Yayındaki yazılarda kullanılmaz.
    /// </summary>
    public ContentReviewStatus ReviewStatus { get; set; } = ContentReviewStatus.Draft;

    /// <summary>Yöneticinin "düzeltme iste" notu.</summary>
    public string? ReviewNote { get; set; }

    /// <summary>Yazıyı panelde oluşturan kullanıcı (eski/örnek yazılarda boş).</summary>
    public int? CreatedByUserId { get; set; }

    /// <summary>Son kez onaya gönderildiği zaman.</summary>
    public DateTime? SubmittedAt { get; set; }
}

