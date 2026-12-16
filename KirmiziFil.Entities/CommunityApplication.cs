namespace KirmiziFil.Entities;

public enum CommunityApplicationType
{
    Volunteer = 0,
    Member = 1
}

public enum CommunityApplicationStatus
{
    New = 0,
    Contacted = 1,

    /// <summary>Gönüllü/üye olarak aramıza katıldı.</summary>
    Active = 2,

    /// <summary>Uygun olmadı ya da vazgeçti.</summary>
    Closed = 3
}

/// <summary>Sitedeki "Gönüllü ol" ve "Destekçi üye ol" formlarından gelen başvuru (kişisel veri).</summary>
public class CommunityApplication : BaseEntity
{
    public CommunityApplicationType Type { get; set; }

    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Gönüllü: seçilen alanlar, virgülle ("Tamir, Kafe").</summary>
    public string? Areas { get; set; }

    /// <summary>Gönüllü: ne zaman müsait ("Hafta sonu", "Akşamları").</summary>
    public string? Availability { get; set; }

    /// <summary>Üye: seçilen destek planı ("Aylık", "Yıllık").</summary>
    public string? Plan { get; set; }

    /// <summary>Beceriler, deneyim ya da not.</summary>
    public string? Message { get; set; }

    /// <summary>Gönüllü Taahhütnamesi'ni kabul ettiği an (gönüllü başvurusunda zorunlu).</summary>
    public DateTime? CommitmentAcceptedAt { get; set; }

    /// <summary>Aydınlatma metnini okuduğunu işaretlediği an.</summary>
    public DateTime NoticeAcknowledgedAt { get; set; }

    public CommunityApplicationStatus Status { get; set; } = CommunityApplicationStatus.New;
    public string? AdminNote { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
