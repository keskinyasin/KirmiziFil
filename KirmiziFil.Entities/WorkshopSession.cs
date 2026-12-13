namespace KirmiziFil.Entities;

public class WorkshopSession
{
    public int Id { get; set; }

    public int WorkshopId { get; set; }

    public Workshop? Workshop { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    /// <summary>Kurslarda bu derste işlenecek konu (ders programı).</summary>
    public string? Topic { get; set; }

    /// <summary>Konunun İngilizcesi.</summary>
    public string? TopicEn { get; set; }
}
