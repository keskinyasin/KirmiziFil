namespace KirmiziFil.Web.Entities;

public class BlogPost : BaseEntity
{
    public string Title { get; set; } = "";

    public string Slug { get; set; } = "";

    public string Summary { get; set; } = "";

    public string Content { get; set; } = "";

    public string Category { get; set; } = "";

    public string Author { get; set; } = "";

    public string? ImageUrl { get; set; }

    public DateTime? PublishedAt { get; set; }

    public bool IsPublished { get; set; }
}
