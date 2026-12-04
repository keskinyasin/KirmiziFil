namespace KirmiziFil.Web.ViewModels;

public class PageHeroViewModel
{
    public string Eyebrow { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>red, green, yellow veya blue</summary>
    public string Color { get; set; } = "red";

    public string? PrimaryButtonText { get; set; }
    public string? PrimaryButtonUrl { get; set; }
    public string? SecondaryButtonText { get; set; }
    public string? SecondaryButtonUrl { get; set; }
}
