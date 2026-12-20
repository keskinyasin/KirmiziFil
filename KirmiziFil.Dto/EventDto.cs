using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class EventDto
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
    public string Category { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Location { get; set; }
    public decimal Price { get; set; }
    
    /// <summary>Rezervasyon ücreti (havale/EFT, toplam ücretten düşülür); boşsa yok.</summary>
    public decimal? DepositAmount { get; set; }
    public int? InstallmentCount { get; set; }
    public ParticipationType Participation { get; set; }
    public int? Capacity { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    /// <summary>Onaylı kayıt sayısı</summary>
    public int ConfirmedCount { get; set; }

    /// <summary>Etkinlik başlamadıysa ve katılım için form gerekiyorsa true</summary>
    public bool IsRegistrationOpen { get; set; }

    /// <summary>İptal edildiyse sitede "İptal edildi" görünür, kayıt kapanır.</summary>
    public bool IsCancelled { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe gösteriliyor.</summary>
    public bool IsTurkishOnly { get; set; }
}
