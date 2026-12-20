namespace KirmiziFil.Entities;

public class Workshop : BaseEntity, IReviewable, IHasCoverImage, IActivity
{
    public string Title { get; set; } = "";

    /// <summary>Başlığın satırlı hali (panelde Enter ile bölündüyse, örn. "…:\n4 Haftalık…"); yoksa null. Title tek satırdır.</summary>
    public string? DisplayTitle { get; set; }

    public string Slug { get; set; } = "";

    public string Summary { get; set; } = "";

    public string Description { get; set; } = "";

    public string? Instructor { get; set; }

    public string? Location { get; set; }

    // ---- İngilizce (sitede EN seçilince; boşsa Türkçesi görünür)

    public string? TitleEn { get; set; }

    public string? SummaryEn { get; set; }

    public string? DescriptionEn { get; set; }

    public string? LocationEn { get; set; }

    public string? AgeGroupEn { get; set; }

    public string? PrerequisitesEn { get; set; }

    public string? PricingNoteEn { get; set; }

    /// <summary>Atölye ya da kurs (ayrı bölümlerde görünür).</summary>
    public WorkshopKind Kind { get; set; } = WorkshopKind.Workshop;

    // ---- Yalnızca kurslarda

    public CourseLevel? Level { get; set; }

    /// <summary>Örn. "Yetişkin", "8–12 yaş".</summary>
    public string? AgeGroup { get; set; }

    /// <summary>Katılmadan önce bilinmesi/getirilmesi gerekenler.</summary>
    public string? Prerequisites { get; set; }

    /// <summary>Ücret taksitle ödenebiliyorsa taksit sayısı (Price toplam ücrettir).</summary>
    public int? InstallmentCount { get; set; }

    /// <summary>Ücretle ilgili ek bilgi, örn. "Malzeme dahil" ya da "Aylık ödeme".</summary>
    public string? PricingNote { get; set; }

    /// <summary>Kurs bitince devam şartını sağlayanlara katılım sertifikası verilir.</summary>
    public bool CertificateEnabled { get; set; }

    /// <summary>Sertifika için en az devam oranı (yüzde), örn. 80.</summary>
    public int? CertificateMinAttendance { get; set; }

    /// <summary>0 = ücretsiz</summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Rezervasyon ücreti (havale/EFT ile, süresi içinde); boşsa alınmaz. Toplam ücretten düşülür, iade edilmez.
    /// </summary>
    public decimal? DepositAmount { get; set; }

    /// <summary>null = sınırsız (herkesin kaydı onaylanır, bekleme listesi olmaz).</summary>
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

    public List<WorkshopSession> Sessions { get; set; } = new();

    public List<WorkshopRegistration> Registrations { get; set; } = new();
}
