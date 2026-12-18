namespace KirmiziFil.Entities;

public class WorkshopRegistration : BaseEntity, IRegistration
{
    public int WorkshopId { get; set; }

    public Workshop? Workshop { get; set; }

    public string FullName { get; set; } = "";

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Note { get; set; }

    public RegistrationStatus Status { get; set; }

    public DateTime ConsentGivenAt { get; set; }

    /// <summary>"Site" ya da "Panel" (elle eklenen).</summary>
    public string Source { get; set; } = RegistrationSources.Site;

    /// <summary>Yoklama: true geldi, false gelmedi, null işaretlenmedi.</summary>
    public bool? Attended { get; set; }

    public DateTime? StatusChangedAt { get; set; }

    /// <summary>"Visitor" ya da "Panel" (iptal edildiyse).</summary>
    public string? CancelledBy { get; set; }

    /// <summary>"en" ya da boş (Türkçe): e-postaların dili.</summary>
    public string? Language { get; set; }

    public decimal? DepositAmount { get; set; }
    public DateTime? PaymentDueAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? DepositTermsAcceptedAt { get; set; }
}
