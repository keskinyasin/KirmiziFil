namespace KirmiziFil.Dto;

/// <summary>Admin blog listesindeki bir satır.</summary>
public class BlogPostAdminListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";
    public string? ImageUrl { get; set; }
    public ContentState State { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Bu kullanıcı yazıyı açıp düzenleyebilir mi?</summary>
    public bool CanEdit { get; set; }

    /// <summary>İngilizce başlığı yazılmış mı (listede "EN eksik" rozeti).</summary>
    public bool HasEnglish { get; set; }

    public bool IsLive => State == ContentState.Published;
}

/// <summary>Blog yazısı ekleme/düzenleme formunun verisi.</summary>
public class BlogPostEditDto
{
    public string Title { get; set; } = "";

    /// <summary>Boşsa başlıktan üretilir.</summary>
    public string? Slug { get; set; }

    public string Summary { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";
    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    /// <summary>Editörden gelen HTML; kaydedilirken temizlenir.</summary>
    public string Content { get; set; } = "";

    /// <summary>Yayın tarihi. Boşsa yayınlanırken şimdiki zaman. İleri bir tarih yazıyı zamanlar.</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>İngilizce sürüm (boş alanlarda sitede Türkçesi görünür).</summary>
    public string? TitleEn { get; set; }
    public string? SummaryEn { get; set; }

    /// <summary>İngilizce içerik HTML'i; kaydedilirken temizlenir.</summary>
    public string? ContentEn { get; set; }
}

/// <summary>Düzenleme ekranı için yazı + durum bilgisi.</summary>
public class BlogPostEditorDto
{
    public int Id { get; set; }
    public BlogPostEditDto Post { get; set; } = new();
    public ContentState State { get; set; }

    /// <summary>Yöneticinin düzeltme notu.</summary>
    public string? ReviewNote { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public bool CanEdit { get; set; }
}
