using System.Globalization;
using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class LatestPostsViewModel
{
    public string AllPostsUrl { get; set; } = "#";
    public List<BlogPostItem> Posts { get; set; } = new();
}

public class BlogPostItem
{
    private static CultureInfo Turkish => KirmiziFil.Web.Localization.SiteCulture.Dates;

    private static readonly Dictionary<string, string> CategoryColors = new()
    {
        ["Repair"] = "red",
        ["Tamir"] = "red",
        ["Atölye"] = "yellow",
        ["Vegan Food"] = "blue",
        ["İkinci El"] = "green",
        ["Workshop"] = "yellow",
        ["Kafe"] = "blue"
    };

    public string Title { get; set; } = "";

    /// <summary>Başlık satırlarıyla (panelde Enter ile bölündüyse); görünümde "title-lines" sınıfıyla alt satıra geçer.</summary>
    public string DisplayTitle { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "";
    public string Color { get; set; } = "red";
    public string Date { get; set; } = "";
    public string DateIso { get; set; } = "";
    public string Url { get; set; } = "#";
    public string? ImageUrl { get; set; }
    public CoverImageViewModel? Cover { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış: Türkçe metin "Türkçe" notuyla gösterilir.</summary>
    public bool IsTurkishOnly { get; set; }

    public static BlogPostItem FromDto(BlogPostDto entity)
    {
        var publishedAt = entity.PublishedAt ?? entity.CreatedAt;

        return new BlogPostItem
        {
            Title = entity.Title,
            DisplayTitle = entity.DisplayTitle,
            IsTurkishOnly = entity.IsTurkishOnly,
            Summary = entity.Summary,
            Category = entity.Category,
            Color = CategoryColors.GetValueOrDefault(entity.Category, "red"),
            Date = publishedAt.ToString("d MMMM yyyy", Turkish),
            DateIso = publishedAt.ToString("yyyy-MM-dd"),
            Url = $"/blog/{entity.Slug}",
            ImageUrl = entity.ImageUrl,
            Cover = CoverImageViewModel.From(entity.ImageUrl, entity.ImageContain, entity.ImageFocus)
        };
    }
}
