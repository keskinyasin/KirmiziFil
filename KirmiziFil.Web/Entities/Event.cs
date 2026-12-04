namespace KirmiziFil.Web.Entities;

public class Event : BaseEntity
{
    public string Title { get; set; } = "";

    public string Slug { get; set; } = "";

    /// <summary>Serbest metin. "Repair" olanlar Repair sayfasında da listelenir.</summary>
    public string Category { get; set; } = "";

    public string Summary { get; set; } = "";

    public string? Description { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? Location { get; set; }

    /// <summary>0 = ücretsiz</summary>
    public decimal Price { get; set; }

    public ParticipationType Participation { get; set; } = ParticipationType.None;

    /// <summary>Yalnızca Participation = Registration iken kullanılır.</summary>
    public int? Capacity { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsPublished { get; set; }

    public List<EventRegistration> Registrations { get; set; } = new();
}
