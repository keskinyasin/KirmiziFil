namespace KirmiziFil.Entities;

public class Event : BaseEntity, IReviewable, IHasCoverImage, IActivity
{
    public string Title { get; set; } = "";

    /// <summary>Başlığın satırlı hali (panelde Enter ile bölündüyse, örn. "…:\n4 Haftalık…"); yoksa null. Title tek satırdır.</summary>
    public string? DisplayTitle { get; set; }

    public string Slug { get; set; } = "";

    /// <summary>Serbest metin. "Repair" olanlar Repair sayfasında da listelenir.</summary>
    public string Category { get; set; } = "";

    public string Summary { get; set; } = "";

    public string? Description { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? Location { get; set; }

    // ---- İngilizce (sitede EN seçilince; boşsa Türkçesi görünür)

    public string? TitleEn { get; set; }

    public string? SummaryEn { get; set; }

    public string? DescriptionEn { get; set; }

    public string? LocationEn { get; set; }


    /// <summary>0 = ücretsiz</summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Rezervasyon ücreti (havale/EFT ile, süresi içinde); boşsa alınmaz. Toplam ücretten düşülür, iade edilmez.
    /// </summary>
    public decimal? DepositAmount { get; set; }

    /// <summary>Ücret taksitle ödenebiliyorsa taksit sayısı (Price toplam ücrettir); boşsa taksit yok.</summary>
    public int? InstallmentCount { get; set; }

    public ParticipationType Participation { get; set; } = ParticipationType.None;

    /// <summary>Yalnızca Participation = Registration iken kullanılır.</summary>
    public int? Capacity { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur" (bkz. IHasCoverImage).</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    public bool IsPublished { get; set; }

    // ---- Asgari katılımcı ve iptal (IActivity)

    public int? MinParticipants { get; set; }

    public int? DecisionHoursBefore { get; set; }

    public DateTime? GoAheadAt { get; set; }

    public DateTime? DecisionNotifiedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public string? CancellationMessage { get; set; }

    // ---- Onay akışı (IReviewable)

    public ContentReviewStatus ReviewStatus { get; set; } = ContentReviewStatus.Draft;

    public string? ReviewNote { get; set; }

    public int? CreatedByUserId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public List<EventRegistration> Registrations { get; set; } = new();
}
