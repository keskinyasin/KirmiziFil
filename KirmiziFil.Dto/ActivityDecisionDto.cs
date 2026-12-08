namespace KirmiziFil.Dto;

/// <summary>Asgari katılımcıya ulaşılmamış, karar bekleyen atölye/etkinlik.</summary>
public class ActivityDecisionDto
{
    public RegistrationTarget Target { get; set; }
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime DecisionAt { get; set; }
    public int Confirmed { get; set; }
    public int Minimum { get; set; }
    public bool AdminNotified { get; set; }

    public bool IsCourse { get; set; }

    /// <summary>Panel adresindeki tür: "atolyeler", "kurslar" ya da "etkinlikler".</summary>
    public string Kind => ActivityKinds.AdminSlug(Target, IsCourse);
}
