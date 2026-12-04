namespace KirmiziFil.Web.Entities;

public class Workshop : BaseEntity
{
    public string Title { get; set; } = "";

    public string Slug { get; set; } = "";

    public string Summary { get; set; } = "";

    public string Description { get; set; } = "";

    public string? Instructor { get; set; }

    public string? Location { get; set; }

    /// <summary>0 = ücretsiz</summary>
    public decimal Price { get; set; }

    public int Capacity { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsPublished { get; set; }

    public List<WorkshopSession> Sessions { get; set; } = new();

    public List<WorkshopRegistration> Registrations { get; set; } = new();
}
