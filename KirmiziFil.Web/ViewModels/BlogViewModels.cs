using System.ComponentModel.DataAnnotations;
using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class BlogIndexViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();

    public string? Search { get; set; }
    public string? SelectedCategory { get; set; }

    /// <summary>"yyyy-MM" biçiminde seçili ay, örn. "2026-12"</summary>
    public string? SelectedMonth { get; set; }

    public List<BlogFilterLink> Categories { get; set; } = new();
    public List<BlogArchiveOption> ArchiveMonths { get; set; } = new();
    public List<BlogPostItem> Posts { get; set; } = new();

    public int TotalCount { get; set; }
    public bool IsFiltered { get; set; }
    public string ClearFiltersUrl { get; set; } = "/blog";
    public List<PageLink> Pages { get; set; } = new();
    public string? PreviousPageUrl { get; set; }
    public string? NextPageUrl { get; set; }

    public NewsletterBoxViewModel Newsletter { get; set; } = new();
}

public class BlogFilterLink
{
    public string Label { get; set; } = "";
    public string Url { get; set; } = "#";
    public bool IsActive { get; set; }
}

public class BlogArchiveOption
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
}

public class PageLink
{
    public int Number { get; set; }
    public string Url { get; set; } = "#";
    public bool IsCurrent { get; set; }
}

public class BlogDetailViewModel
{
    public BlogArticle Post { get; set; } = new();
    public List<BlogPostItem> Related { get; set; } = new();
    public NewsletterBoxViewModel Newsletter { get; set; } = new();
}

public class BlogArticle
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;

    public string Title { get; set; } = "";

    /// <summary>Başlık satırlarıyla (panelde Enter ile bölündüyse); görünümde "title-lines" sınıfıyla alt satıra geçer.</summary>
    public string DisplayTitle { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "";
    public string CategoryUrl { get; set; } = "/blog";
    public string Color { get; set; } = "red";
    public string Author { get; set; } = "";
    public string Date { get; set; } = "";
    public string DateIso { get; set; } = "";
    public int ReadingMinutes { get; set; }
    public string? ImageUrl { get; set; }

    /// <summary>Business katmanında temizlenmiş, güvenli HTML.</summary>
    public string ContentHtml { get; set; } = "";

    /// <summary>Sitede EN seçili ama yazının İngilizcesi yok.</summary>
    public bool IsTurkishOnly { get; set; }

    public static BlogArticle FromDto(BlogPostDetailDto dto)
    {
        var card = BlogPostItem.FromDto(dto);
        var publishedAt = dto.PublishedAt ?? dto.CreatedAt;

        return new BlogArticle
        {
            Title = dto.Title,
            DisplayTitle = dto.DisplayTitle,
            Summary = dto.Summary,
            Category = dto.Category,
            CategoryUrl = "/blog?kategori=" + Uri.EscapeDataString(dto.Category),
            Color = card.Color,
            Author = dto.Author,
            Date = publishedAt.ToString("d MMMM yyyy", Turkish),
            DateIso = publishedAt.ToString("yyyy-MM-dd"),
            ReadingMinutes = dto.ReadingMinutes,
            ImageUrl = dto.ImageUrl,
            ContentHtml = dto.ContentHtml,
            IsTurkishOnly = dto.IsTurkishOnly
        };
    }
}

public class NewsletterBoxViewModel
{
    /// <summary>Gönderimden sonra dönülecek sayfa</summary>
    public string ReturnUrl { get; set; } = "/";

    /// <summary>Son gönderimin sonucu (TempData'dan)</summary>
    public string? Message { get; set; }
    public bool IsError { get; set; }

    public NewsletterFormModel Form { get; set; } = new();
}

public class NewsletterFormModel
{
    [Required(ErrorMessage = "Lütfen e-posta adresini yaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150)]
    public string Email { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için aydınlatma metnini okuduğunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Spam botları için gizli alan.</summary>
    public string? Website { get; set; }
}

/// <summary>/blog/yaz: ziyaretçinin blog yazısı gönderdiği sayfa.</summary>
public class BlogWritePageViewModel
{
    public PageHeroViewModel Hero { get; set; } = new();

    public BlogWriteFormModel Form { get; set; } = new();

    public bool SubmitSucceeded { get; set; }
}

public class BlogWriteFormModel
{
    public const int MinTextLength = 300;
    public const int MaxTextLength = 20000;

    [Display(Name = "Adın ve soyadın")]
    [Required(ErrorMessage = "Adını yaz; yazı bu adla yayınlanır.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Adın {2} ile {1} karakter arasında olmalı.")]
    public string Name { get; set; } = "";

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresini yaz; yazınla ilgili sana buradan ulaşacağız.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(150, ErrorMessage = "En fazla {1} karakter yazabilirsin.")]
    public string Email { get; set; } = "";

    [Display(Name = "Başlık")]
    [Required(ErrorMessage = "Yazına bir başlık ver.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Başlık {2} ile {1} karakter arasında olmalı.")]
    public string Title { get; set; } = "";

    [Display(Name = "Yazın")]
    [Required(ErrorMessage = "Yazını yaz.")]
    [StringLength(MaxTextLength, MinimumLength = MinTextLength, ErrorMessage = "Yazın {2} ile {1} karakter arasında olmalı.")]
    public string Text { get; set; } = "";

    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için onay kutusunu işaretlemelisin.")]
    public bool ConsentAccepted { get; set; }

    /// <summary>Gizli alan: doluysa gönderen büyük olasılıkla bir bot.</summary>
    public string? Website { get; set; }

    public BlogSubmissionCreateDto ToDto(string? photoPath, string? language) => new()
    {
        Name = Name,
        Email = Email,
        Title = Title,
        Text = Text,
        PhotoPath = photoPath,
        Language = language
    };
}
