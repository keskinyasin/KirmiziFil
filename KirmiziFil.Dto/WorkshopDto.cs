namespace KirmiziFil.Dto;

public class WorkshopDto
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
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Instructor { get; set; }
    public string? Location { get; set; }
    public decimal Price { get; set; }
    
    /// <summary>Rezervasyon ücreti (havale/EFT, toplam ücretten düşülür); boşsa yok.</summary>
    public decimal? DepositAmount { get; set; }
    /// <summary>null = sınırsız</summary>
    public int? Capacity { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    /// <summary>Tarihe göre sıralı oturumlar</summary>
    public List<WorkshopSessionDto> Sessions { get; set; } = new();

    /// <summary>Onaylı kayıt sayısı</summary>
    public int ConfirmedCount { get; set; }

    /// <summary>İlk oturum başlamadıysa true</summary>
    public bool IsRegistrationOpen { get; set; }

    /// <summary>İptal edildiyse sitede "İptal edildi" görünür, kayıt kapanır.</summary>
    public bool IsCancelled { get; set; }

    public KirmiziFil.Entities.WorkshopKind Kind { get; set; }
    public KirmiziFil.Entities.CourseLevel? Level { get; set; }
    public string? AgeGroup { get; set; }
    public string? Prerequisites { get; set; }
    public int? InstallmentCount { get; set; }
    public string? PricingNote { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe gösteriliyor.</summary>
    public bool IsTurkishOnly { get; set; }
}

public class WorkshopSessionDto
{
    /// <summary>Kayıtlı oturumun Id'si (yeni eklenende boş).</summary>
    public int? Id { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    /// <summary>Kurslarda dersin konusu.</summary>
    public string? Topic { get; set; }

    /// <summary>Konunun İngilizcesi (yalnızca panel düzenleme formunda).</summary>
    public string? TopicEn { get; set; }
}
