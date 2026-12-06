using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class BlogEditViewModel
{
    /// <summary>null: yeni yazı.</summary>
    public int? Id { get; set; }

    public BlogPostFormModel Form { get; set; } = new();

    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

    /// <summary>Yazı şu an sitede görünüyorsa adresi.</summary>
    public string? LiveUrl { get; set; }

    public BlogPostState State { get; set; } = BlogPostState.Draft;

    /// <summary>Yöneticinin düzeltme notu (editöre gösterilir).</summary>
    public string? ReviewNote { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public bool IsAdmin { get; set; }

    /// <summary>Yönetici "düzeltme iste" derken yazdığı not (hata sonrası formu korumak için).</summary>
    public string? NewReviewNote { get; set; }
}

public class BlogListViewModel
{
    public IReadOnlyList<BlogPostAdminListItemDto> Posts { get; set; } = Array.Empty<BlogPostAdminListItemDto>();

    /// <summary>null: tümü.</summary>
    public BlogPostState? Filter { get; set; }

    public IReadOnlyList<BlogPostAdminListItemDto> AllPosts { get; set; } = Array.Empty<BlogPostAdminListItemDto>();

    public int CountOf(BlogPostState state) => AllPosts.Count(p => p.State == state);
}

public static class BlogStateLabels
{
    public static string Name(BlogPostState state) => state switch
    {
        BlogPostState.Draft => "Taslak",
        BlogPostState.PendingReview => "Onay bekliyor",
        BlogPostState.ChangesRequested => "Düzeltme istendi",
        BlogPostState.Scheduled => "Zamanlandı",
        BlogPostState.Published => "Yayında",
        _ => state.ToString()
    };

    public static string BadgeClass(BlogPostState state) => state switch
    {
        BlogPostState.Published => "admin-badge--success",
        BlogPostState.PendingReview => "admin-badge--accent",
        BlogPostState.ChangesRequested => "admin-badge--danger",
        BlogPostState.Scheduled => "admin-badge--info",
        _ => "admin-badge--muted"
    };
}

public class BlogPostFormModel
{
    [Display(Name = "Başlık")]
    [Required(ErrorMessage = "Başlık yaz.")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string Title { get; set; } = "";

    [Display(Name = "Adres")]
    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Slug { get; set; }

    [Display(Name = "Özet")]
    [Required(ErrorMessage = "Kısa bir özet yaz; listelerde ve paylaşımlarda görünür.")]
    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string Summary { get; set; } = "";

    [Display(Name = "Kategori")]
    [Required(ErrorMessage = "Bir kategori seç ya da yaz.")]
    [StringLength(60, ErrorMessage = "En fazla {1} karakter.")]
    public string Category { get; set; } = "";

    [Display(Name = "Yazar")]
    [Required(ErrorMessage = "Yazar adını yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string Author { get; set; } = "";

    [StringLength(300)]
    public string? ImageUrl { get; set; }

    public string Content { get; set; } = "";

    [Display(Name = "Yayın tarihi")]
    public DateTime? PublishedAt { get; set; }

    public static BlogPostFormModel FromDto(BlogPostEditDto dto) => new()
    {
        Title = dto.Title,
        Slug = dto.Slug,
        Summary = dto.Summary,
        Category = dto.Category,
        Author = dto.Author,
        ImageUrl = dto.ImageUrl,
        Content = dto.Content,
        PublishedAt = dto.PublishedAt
    };

    public BlogPostEditDto ToDto() => new()
    {
        Title = Title,
        Slug = Slug,
        Summary = Summary,
        Category = Category,
        Author = Author,
        ImageUrl = ImageUrl,
        Content = Content,
        PublishedAt = PublishedAt
    };
}
