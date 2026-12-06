namespace KirmiziFil.Dto;

public enum ShareTarget
{
    Blog,
    Workshop,
    Event
}

/// <summary>"Paylaşıma hazırla" ekranı: görsel için bilgiler ve platformlara hazır metinler.</summary>
public class ShareKitDto
{
    public ShareTarget Target { get; set; }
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
}
