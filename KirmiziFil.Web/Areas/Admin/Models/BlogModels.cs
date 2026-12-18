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

    public ContentState State { get; set; } = ContentState.Draft;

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
    public ContentState? Filter { get; set; }

    public IReadOnlyList<BlogPostAdminListItemDto> AllPosts { get; set; } = Array.Empty<BlogPostAdminListItemDto>();

    public int CountOf(ContentState state) => AllPosts.Count(p => p.State == state);
}

public static class ContentStateLabels
{
    public static string Name(ContentState state) => state switch
    {
        ContentState.Draft => "Taslak",
        ContentState.PendingReview => "Onay bekliyor",
        ContentState.ChangesRequested => "Düzeltme istendi",
        ContentState.Scheduled => "Zamanlandı",
        ContentState.Published => "Yayında",
        _ => state.ToString()
    };

    public static string BadgeClass(ContentState state) => state switch
    {
        ContentState.Published => "admin-badge--success",
        ContentState.PendingReview => "admin-badge--accent",
        ContentState.ChangesRequested => "admin-badge--danger",
        ContentState.Scheduled => "admin-badge--info",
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

    /// <summary>true: "Tam sığdır", false: "Doldur".</summary>
    public bool ImageContain { get; set; }

    [StringLength(20)]
    public string? ImageFocus { get; set; }

    public string Content { get; set; } = "";

    [Display(Name = "Yayın tarihi")]
    public DateTime? PublishedAt { get; set; }

    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? TitleEn { get; set; }

    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string? SummaryEn { get; set; }

    public string? ContentEn { get; set; }

    public static BlogPostFormModel FromDto(BlogPostEditDto dto) => new()
    {
        Title = dto.Title,
        Slug = dto.Slug,
        Summary = dto.Summary,
        Category = dto.Category,
        Author = dto.Author,
        ImageUrl = dto.ImageUrl,
        ImageContain = dto.ImageContain,
        ImageFocus = dto.ImageFocus,
        Content = dto.Content,
        PublishedAt = dto.PublishedAt,
        TitleEn = dto.TitleEn,
        SummaryEn = dto.SummaryEn,
        ContentEn = dto.ContentEn
    };

    public BlogPostEditDto ToDto() => new()
    {
        Title = Title,
        Slug = Slug,
        Summary = Summary,
        Category = Category,
        Author = Author,
        ImageUrl = ImageUrl,
        ImageContain = ImageContain,
        ImageFocus = ImageFocus,
        Content = Content,
        PublishedAt = PublishedAt,
        TitleEn = TitleEn,
        SummaryEn = SummaryEn,
        ContentEn = ContentEn
    };
}

public class BlogSubmissionListViewModel
{
    public required IReadOnlyList<KirmiziFil.Dto.BlogSubmissionDto> Items { get; init; }

    /// <summary>null: reddedilenler hariç hepsi.</summary>
    public KirmiziFil.Entities.BlogSubmissionStatus? Filter { get; init; }

    public required IReadOnlyDictionary<KirmiziFil.Entities.BlogSubmissionStatus, int> Counts { get; init; }

    public int CountOf(KirmiziFil.Entities.BlogSubmissionStatus status) => Counts.GetValueOrDefault(status);
}

public class BlogSubmissionDetailViewModel
{
    public required KirmiziFil.Dto.BlogSubmissionDto Submission { get; init; }

    /// <summary>Taslağa çevrildiyse blog yazısı hâlâ duruyor mu?</summary>
    public bool PostExists { get; init; }

    public bool HasPhoto { get; init; }
}
