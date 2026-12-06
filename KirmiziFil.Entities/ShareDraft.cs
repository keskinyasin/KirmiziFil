namespace KirmiziFil.Entities;

/// <summary>
/// Paylaşım paketinde (Instagram görselleri, sosyal medya metinleri) elle yapılan değişiklikler.
/// Boş bırakılan alanlar içerikten otomatik üretilir. Editörün değişiklikleri yönetici onayıyla kullanılabilir.
/// </summary>
public class ShareDraft : BaseEntity
{
    public ShareTarget Target { get; set; }

    /// <summary>Blog yazısı, atölye ya da etkinliğin Id'si.</summary>
    public int ItemId { get; set; }

    public string? ImageLabel { get; set; }
    public string? ImageTitle { get; set; }
    public string? ImageDateLine { get; set; }
    public string? ImageLocation { get; set; }
    public string? ImageExtras { get; set; }
    public string? ImageSummary { get; set; }

    public string? InstagramCaption { get; set; }
    public string? FacebookText { get; set; }
    public string? XText { get; set; }
    public string? WhatsAppText { get; set; }

    public ShareDraftStatus Status { get; set; } = ShareDraftStatus.Draft;

    /// <summary>Yöneticinin "düzeltme iste" notu.</summary>
    public string? ReviewNote { get; set; }

    public int? UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public int? SubmittedByUserId { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public enum ShareDraftStatus
{
    Draft,
    PendingReview,
    ChangesRequested,
    Approved
}
