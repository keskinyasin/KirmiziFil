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

    // ---- Görsel düzeni (boşsa otomatik) ----

    /// <summary>Bandın rengi: red, green, yellow, blue, petrol, cream. Boşsa türün rengi.</summary>
    public string? ImageColor { get; set; }

    /// <summary>Gönderide fotoğraf alanının yüksekliği (1080 genişlikte piksel). Boşsa kare (1080).</summary>
    public int? PostSplit { get; set; }

    /// <summary>Hikâyede fotoğraf alanının yüksekliği. Boşsa gönderiyle aynı.</summary>
    public int? StorySplit { get; set; }

    /// <summary>Fotoğraf yakınlaştırma, yüzde (100–300).</summary>
    public int? ImageZoom { get; set; }

    /// <summary>Fotoğrafın konumu, yüzde (0–100). Boşsa içeriğin odak ayarı.</summary>
    public int? ImageFocusX { get; set; }
    public int? ImageFocusY { get; set; }

    /// <summary>Başlık boyutu, yüzde (70–130).</summary>
    public int? TitleScale { get; set; }

    /// <summary>"center" ya da boş (sola).</summary>
    public string? TextAlign { get; set; }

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
