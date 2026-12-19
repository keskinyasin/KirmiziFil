using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

// ---------------- Atölye ----------------

public class WorkshopAdminListItemDto
{
    public int Id { get; set; }
    /// <summary>İngilizce başlığı yazılmış mı (listede "EN eksik" işareti).</summary>
    public bool HasEnglish { get; set; }

    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? ImageUrl { get; set; }
    public ContentState State { get; set; }
    public DateTime? FirstSession { get; set; }
    public DateTime? LastSession { get; set; }
    public int SessionCount { get; set; }

    /// <summary>null = sınırsız</summary>
    public int? Capacity { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
    public bool CanEdit { get; set; }
    public bool IsCancelled { get; set; }

    /// <summary>Son oturumu geçmiş.</summary>
    public bool IsPast => LastSession is not null && LastSession < DateTime.Now;

    public WorkshopKind Kind { get; set; }
}

public class WorkshopEditDto
{
    /// <summary>Yeni kayıtta türü belirler; düzenlemede değişmez.</summary>
    public WorkshopKind Kind { get; set; }

    public CourseLevel? Level { get; set; }
    public string? AgeGroup { get; set; }
    public string? Prerequisites { get; set; }
    public int? InstallmentCount { get; set; }
    public string? PricingNote { get; set; }
    public bool CertificateEnabled { get; set; }
    public int? CertificateMinAttendance { get; set; }

    public string Title { get; set; } = "";
    public string? Slug { get; set; }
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
    public List<WorkshopSessionDto> Sessions { get; set; } = new();

    /// <summary>En az katılımcı; boşsa kural yok.</summary>
    public int? MinParticipants { get; set; }

    /// <summary>Başlangıçtan kaç saat önce karar verilecek.</summary>
    public int? DecisionHoursBefore { get; set; }

    /// <summary>İngilizce metinler (sitede EN seçilince; boşsa Türkçesi görünür).</summary>
    public EnglishTextDto English { get; set; } = new();
}

public class WorkshopEditorDto
{
    public int Id { get; set; }
    public WorkshopEditDto Item { get; set; } = new();
    public ContentState State { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool CanEdit { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
}

// ---------------- Etkinlik ----------------

public class EventAdminListItemDto
{
    public int Id { get; set; }
    /// <summary>İngilizce başlığı yazılmış mı (listede "EN eksik" işareti).</summary>
    public bool HasEnglish { get; set; }

    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Category { get; set; } = "";
    public string? ImageUrl { get; set; }
    public ContentState State { get; set; }
    public DateTime StartDate { get; set; }
    public ParticipationType Participation { get; set; }
    public int? Capacity { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
    public bool CanEdit { get; set; }
    public bool IsCancelled { get; set; }

    public bool IsPast => StartDate < DateTime.Now;
}

public class EventEditDto
{
    public string Title { get; set; } = "";
    public string? Slug { get; set; }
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

    /// <summary>En az katılımcı; boşsa kural yok.</summary>
    public int? MinParticipants { get; set; }

    /// <summary>Başlangıçtan kaç saat önce karar verilecek.</summary>
    public int? DecisionHoursBefore { get; set; }

    /// <summary>İngilizce metinler (sitede EN seçilince; boşsa Türkçesi görünür).</summary>
    public EnglishTextDto English { get; set; } = new();
}

public class EventEditorDto
{
    public int Id { get; set; }
    public EventEditDto Item { get; set; } = new();
    public ContentState State { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool CanEdit { get; set; }
    public int Confirmed { get; set; }
    public int Waitlisted { get; set; }
}

/// <summary>Atölye/kurs/etkinliğin İngilizce metinleri.</summary>
public class EnglishTextDto
{
    public string? Title { get; set; }
    public string? Summary { get; set; }
    public string? Description { get; set; }
    public string? Location { get; set; }

    // Yalnızca kurslarda
    public string? AgeGroup { get; set; }
    public string? Prerequisites { get; set; }
    public string? PricingNote { get; set; }

    /// <summary>İngilizcesi yazılmış mı (listede "EN eksik" işareti için).</summary>
    public bool HasTitle => !string.IsNullOrWhiteSpace(Title);
}
