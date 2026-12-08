using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>"Paylaşıma hazırla" ekranı: görsel için bilgiler ve platformlara hazır metinler.</summary>
public class ShareKitDto
{
    public ShareTarget Target { get; set; }

    /// <summary>Atölye altyapısındaki bir kurs mu? (adresler ve etiketler için)</summary>
    public bool IsCourse { get; set; }

    /// <summary>Panel adresindeki tür: "blog", "atolyeler", "kurslar", "etkinlikler".</summary>
    public string AdminSlug => ActivityKinds.AdminSlug(Target, IsCourse);
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";

    /// <summary>Görselin üst satırı, örn. "ATÖLYE" ya da "BLOG · REPAIR".</summary>
    public string Label { get; set; } = "";

    /// <summary>Örn. "14 Aralık Cumartesi · 14:00" (blogda boş).</summary>
    public string? DateLine { get; set; }

    /// <summary>Kategori adı olduğu gibi (etiketler için).</summary>
    public string? Category { get; set; }

    public string? Location { get; set; }
    public string? PriceText { get; set; }
    public string? SpotsText { get; set; }

    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }
    public string? ImageFocus { get; set; }

    /// <summary>red, green, yellow, blue (sitedeki kart rengiyle aynı).</summary>
    public string Color { get; set; } = "red";

    /// <summary>Tam adres (kaynak etiketi olmadan).</summary>
    public string Url { get; set; } = "";

    /// <summary>Sitede görünüyor mu (yayında ve tarihi gelmiş)?</summary>
    public bool IsLive { get; set; }

    public bool IsCancelled { get; set; }

    public string InstagramCaption { get; set; } = "";

    /// <summary>Instagram hikâyesindeki bağlantı çıkartması için.</summary>
    public string InstagramStoryUrl { get; set; } = "";

    public string FacebookText { get; set; } = "";
    public string FacebookUrl { get; set; } = "";
    public string XText { get; set; } = "";
    public string WhatsAppText { get; set; } = "";

    // ---- Görseldeki yazılar (otomatik ya da kaydedilmiş taslaktan) ----

    public string ImageLabel { get; set; } = "";
    public string ImageTitle { get; set; } = "";
    public string? ImageDateLine { get; set; }
    public string? ImageLocation { get; set; }
    public string? ImageExtras { get; set; }
    public string? ImageSummary { get; set; }

    // ---- Kaydedilmiş paylaşım taslağı (yoksa her şey otomatik) ----

    public bool HasDraft { get; set; }
    public ShareDraftStatus? DraftStatus { get; set; }
    public string? ReviewNote { get; set; }
    public string? DraftUpdatedBy { get; set; }
    public DateTime? DraftUpdatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

/// <summary>Paylaşım sayfasındaki düzenlenebilir alanlar.</summary>
public class ShareKitEditDto
{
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
}

public enum ShareSaveAction
{
    /// <summary>Editör: taslak olarak kaydet. Yönetici: kaydet ve onayla.</summary>
    Save,
    SubmitForReview,
    Approve,
    RequestChanges,

    /// <summary>Taslağı sil, otomatik yazılara dön.</summary>
    Reset
}
