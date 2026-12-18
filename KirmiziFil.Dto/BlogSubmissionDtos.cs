using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class BlogSubmissionCreateDto
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string? PhotoPath { get; set; }

    /// <summary>"en" ya da null.</summary>
    public string? Language { get; set; }
}

public class BlogSubmissionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string? PhotoPath { get; set; }
    public string? Language { get; set; }
    public BlogSubmissionStatus Status { get; set; }
    public int? BlogPostId { get; set; }
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedNoticeSentAt { get; set; }

    public int WordCount => Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
}

public static class BlogSubmissionLabels
{
    public static readonly BlogSubmissionStatus[] Statuses =
    {
        BlogSubmissionStatus.New, BlogSubmissionStatus.Read, BlogSubmissionStatus.Converted,
        BlogSubmissionStatus.Published, BlogSubmissionStatus.Rejected
    };

    public static string Name(BlogSubmissionStatus status) => status switch
    {
        BlogSubmissionStatus.New => "Yeni",
        BlogSubmissionStatus.Read => "Okundu",
        BlogSubmissionStatus.Converted => "Taslakta",
        BlogSubmissionStatus.Published => "Yayında",
        BlogSubmissionStatus.Rejected => "Yayınlanmayacak",
        _ => status.ToString()
    };

    public static string Badge(BlogSubmissionStatus status) => status switch
    {
        BlogSubmissionStatus.New => "admin-badge--accent",
        BlogSubmissionStatus.Converted => "admin-badge--info",
        BlogSubmissionStatus.Published => "admin-badge--success",
        BlogSubmissionStatus.Rejected => "admin-badge--muted",
        _ => ""
    };
}
