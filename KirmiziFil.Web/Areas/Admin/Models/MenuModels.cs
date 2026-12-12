using System.ComponentModel.DataAnnotations;
using System.Globalization;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class MenuCategoryFormModel
{
    [Required(ErrorMessage = "Başlığın adını yaz.")]
    [StringLength(60, ErrorMessage = "En fazla {1} karakter.")]
    public string Name { get; set; } = "";

    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? Note { get; set; }

    public string Color { get; set; } = "green";

    public bool IsVisible { get; set; } = true;

    public MenuCategoryEditDto ToDto() => new() { Name = Name, Note = Note, Color = Color, IsVisible = IsVisible };

    public static MenuCategoryFormModel FromDto(MenuCategoryDto c) =>
        new() { Name = c.Name, Note = c.Note, Color = c.Color, IsVisible = c.IsVisible };
}

public class MenuCategoryEditViewModel
{
    public int? Id { get; set; }
    public MenuCategoryFormModel Form { get; set; } = new();
    public int ItemCount { get; set; }
}

public class MenuItemFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Bir başlık seç.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Yemeğin adını yaz.")]
    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string Name { get; set; } = "";

    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string? Description { get; set; }

    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string? Ingredients { get; set; }

    /// <summary>"85" ya da "85,50" — virgül de nokta da olur. Boşsa fiyat yazılmaz.</summary>
    [StringLength(12)]
    public string? Price { get; set; }

    public List<MenuTags> Tags { get; set; } = new();

    public bool IsAvailable { get; set; } = true;

    public bool TryParsePrice(out decimal? price)
    {
        price = null;
        var text = (Price ?? "").Trim().Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Trim();

        if (text.Length == 0)
        {
            return true;
        }

        // Binlik ayırıcı kullanılmaz varsayılır: "1.250" yerine "1250" yazılsın
        if (decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0)
        {
            price = value;
            return true;
        }

        return false;
    }

    public MenuItemEditDto ToDto(decimal? price) => new()
    {
        CategoryId = CategoryId,
        Name = Name,
        Description = Description,
        Ingredients = Ingredients,
        Price = price,
        Tags = Tags.Aggregate(MenuTags.None, (all, t) => all | t),
        IsAvailable = IsAvailable
    };

    public static MenuItemFormModel FromDto(MenuItemDto i) => new()
    {
        CategoryId = i.CategoryId,
        Name = i.Name,
        Description = i.Description,
        Ingredients = i.Ingredients,
        Price = i.Price?.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR")),
        Tags = MenuTagInfo.All.Where(t => i.Tags.HasFlag(t.Tag)).Select(t => t.Tag).ToList(),
        IsAvailable = i.IsAvailable
    };
}

public class MenuItemEditViewModel
{
    public int? Id { get; set; }
    public MenuItemFormModel Form { get; set; } = new();
    public IReadOnlyList<MenuCategoryDto> Categories { get; set; } = Array.Empty<MenuCategoryDto>();
}

public class MenuQrViewModel
{
    public string MenuUrl { get; set; } = "";

    /// <summary>Ekranda ve baskıda gösterilecek kısa adres, örn. "kirmizifil.com/menu".</summary>
    public string DisplayUrl { get; set; } = "";

    public string SvgMarkup { get; set; } = "";
}
