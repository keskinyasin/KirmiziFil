namespace KirmiziFil.Dto;

/// <summary>Bir blog yazısının paneldeki durumu.</summary>
public enum BlogPostState
{
    Draft,
    PendingReview,
    ChangesRequested,
    Scheduled,
    Published
}

/// <summary>Formdaki hangi düğmeye basıldığı.</summary>
public enum BlogSaveAction
{
    /// <summary>Taslak olarak kaydet (yayındaysa yayından kaldırır).</summary>
    SaveDraft,

    /// <summary>Editör: onaya gönder.</summary>
    SubmitForReview,

    /// <summary>Yönetici: yayınla / yayındaysa güncelle.</summary>
    Publish,

    /// <summary>Yönetici: notla birlikte editöre geri gönder.</summary>
    RequestChanges
}

/// <summary>İşlemi yapan panel kullanıcısı.</summary>
public class BlogActorDto
{
    public int UserId { get; set; }
    public bool IsAdmin { get; set; }
}

/// <summary>Admin blog listesindeki bir satır.</summary>
public class BlogPostAdminListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";
    public string? ImageUrl { get; set; }
    public BlogPostState State { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>Bu kullanıcı yazıyı açıp düzenleyebilir mi?</summary>
    public bool CanEdit { get; set; }

    public bool IsLive => State == BlogPostState.Published;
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

    /// <summary>Editörden gelen HTML; kaydedilirken temizlenir.</summary>
    public string Content { get; set; } = "";

    /// <summary>Yayın tarihi. Boşsa yayınlanırken şimdiki zaman. İleri bir tarih yazıyı zamanlar.</summary>
    public DateTime? PublishedAt { get; set; }
}

/// <summary>Düzenleme ekranı için yazı + durum bilgisi.</summary>
public class BlogPostEditorDto
{
    public int Id { get; set; }
    public BlogPostEditDto Post { get; set; } = new();
    public BlogPostState State { get; set; }

    /// <summary>Yöneticinin düzeltme notu.</summary>
    public string? ReviewNote { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public bool CanEdit { get; set; }
}
