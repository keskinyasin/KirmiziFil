using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>"Paylaşıma hazırla" ekranı: görsel için bilgiler ve platformlara hazır metinler.</summary>
public class ShareKitDto
{
    public ShareTarget Target { get; set; }

    /// <summary>İngilizce paylaşım (yazılar otomatik, kaydedilmez).</summary>
    public bool IsEnglish { get; set; }

    /// <summary>Atölye altyapısındaki bir kurs mu? (adresler ve etiketler için)</summary>
    public bool IsCourse { get; set; }

    /// <summary>Panel adresindeki tür: "blog", "atolyeler", "kurslar", "etkinlikler".</summary>
    public string AdminSlug => ActivityKinds.AdminSlug(Target, IsCourse);
    public int Id { get; set; }
    public string Title { get; set; } = "";

    /// <summary>Başlığın satırlı hali (panelde Enter ile bölündüyse); görselin varsayılan başlığı.</summary>
    public string? DisplayTitle { get; set; }

    public string Summary { get; set; } = "";

    /// <summary>Görselin üst satırı, örn. "ATÖLYE" ya da "BLOG · REPAIR".</summary>
    public string Label { get; set; } = "";

    /// <summary>Gün(ler), örn. "9 / 16 / 23 / 30 Ocak Cumartesi" (blogda boş).</summary>
    public string? DateLine { get; set; }

    /// <summary>Saat, örn. "Saat: 12.00–15.00" (blogda boş).</summary>
    public string? TimeLine { get; set; }

    /// <summary>Metinlerde tek satır: "9 / 16 / 23 / 30 Ocak Cumartesi · Saat: 12.00–15.00".</summary>
    public string? WhenText => DateLine is null ? null : TimeLine is null ? DateLine : $"{DateLine} · {TimeLine}";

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

    // ---- Görsel düzeni (otomatik ya da kaydedilmiş taslaktan) ----

    /// <summary>Bandın rengi; otomatikte türün rengi (Repair kırmızı, atölye hardal, kurs mavi, etkinlik yeşil, blog petrol).</summary>
    public string ImageColor { get; set; } = "red";

    /// <summary>Gönderide fotoğraf alanının yüksekliği; 1080 = kare.</summary>
    public int PostSplit { get; set; } = ShareLayout.Square;

    /// <summary>Hikâyede fotoğraf alanının yüksekliği; boşsa gönderiyle aynı.</summary>
    public int? StorySplit { get; set; }

    public int ImageZoom { get; set; } = 100;
    public int ImageFocusX { get; set; } = 50;
    public int ImageFocusY { get; set; } = 50;
    public int TitleScale { get; set; } = 100;
    public string TextAlign { get; set; } = "left";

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

    public string? ImageColor { get; set; }
    public int? PostSplit { get; set; }

    /// <summary>Boşsa hikâye gönderiyle aynı fotoğraf yüksekliğini kullanır.</summary>
    public int? StorySplit { get; set; }

    public int? ImageZoom { get; set; }
    public int? ImageFocusX { get; set; }
    public int? ImageFocusY { get; set; }
    public int? TitleScale { get; set; }
    public string? TextAlign { get; set; }
}

/// <summary>Paylaşım görsellerinin ölçüleri ve düzen sınırları (1080 genişlikte piksel).</summary>
public static class ShareLayout
{
    public const int Width = 1080;
    public const int PostHeight = 1350;
    public const int StoryHeight = 1920;

    /// <summary>Fotoğraf alanı kare.</summary>
    public const int Square = 1080;

    public const int MinSplit = 360;

    /// <summary>Bandın en az yüksekliği.</summary>
    public const int MinBand = 200;

    public static readonly string[] Colors = ["red", "green", "yellow", "blue", "petrol", "cream"];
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
