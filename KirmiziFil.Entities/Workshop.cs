namespace KirmiziFil.Entities;

public class Workshop : BaseEntity, IReviewable, IHasCoverImage
{
    public string Title { get; set; } = "";

    public string Slug { get; set; } = "";

    public string Summary { get; set; } = "";

    public string Description { get; set; } = "";

    public string? Instructor { get; set; }

    public string? Location { get; set; }

    /// <summary>0 = ücretsiz</summary>
    public decimal Price { get; set; }

    /// <summary>null = sınırsız (herkesin kaydı onaylanır, bekleme listesi olmaz).</summary>
    public int? Capacity { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>true: "Tam sığdır", false: "Doldur" (bkz. IHasCoverImage).</summary>
    public bool ImageContain { get; set; }

    /// <summary>"Doldur"da odak noktası, örn. "50% 30%".</summary>
    public string? ImageFocus { get; set; }

    public bool IsPublished { get; set; }

    // ---- Onay akışı (IReviewable)

    public ContentReviewStatus ReviewStatus { get; set; } = ContentReviewStatus.Draft;

    public string? ReviewNote { get; set; }

    public int? CreatedByUserId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public List<WorkshopSession> Sessions { get; set; } = new();

    public List<WorkshopRegistration> Registrations { get; set; } = new();
}
