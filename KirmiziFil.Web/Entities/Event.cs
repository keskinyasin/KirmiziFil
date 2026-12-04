namespace KirmiziFil.Web.Entities;

public class Event : BaseEntity
{
    public string Title { get; set; } = "";

    public string Slug { get; set; } = "";

    public string Category { get; set; } = "";

    public string? Description { get; set; }

    public DateTime StartDate { get; set; }

    public string? Location { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsPublished { get; set; }
}
