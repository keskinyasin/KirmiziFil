namespace KirmiziFil.Entities;

/// <summary>
/// Yönetici onayıyla yayınlanan içerik (blog yazısı, atölye, etkinlik).
/// Editör yazar ve onaya gönderir; yönetici onaylayıp yayınlar ya da düzeltme ister.
/// </summary>
public interface IReviewable
{
    bool IsPublished { get; set; }

    /// <summary>Yayında olmayan içeriğin onay durumu.</summary>
    ContentReviewStatus ReviewStatus { get; set; }

    /// <summary>Yöneticinin "düzeltme iste" notu.</summary>
    string? ReviewNote { get; set; }

    /// <summary>İçeriği panelde oluşturan kullanıcı (eski/örnek içerikte boş).</summary>
    int? CreatedByUserId { get; set; }

    /// <summary>Son kez onaya gönderildiği zaman.</summary>
    DateTime? SubmittedAt { get; set; }
}

public enum ContentReviewStatus
{
    Draft,
    PendingReview,
    ChangesRequested
}
