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

    [StringLength(60, ErrorMessage = "En fazla {1} karakter.")]
    public string? NameEn { get; set; }

    [StringLength(200, ErrorMessage = "En fazla {1} karakter.")]
    public string? NoteEn { get; set; }

    public MenuCategoryEditDto ToDto() =>
        new() { Name = Name, Note = Note, Color = Color, IsVisible = IsVisible, NameEn = NameEn, NoteEn = NoteEn };

    public static MenuCategoryFormModel FromDto(MenuCategoryDto c) =>
        new() { Name = c.Name, Note = c.Note, Color = c.Color, IsVisible = c.IsVisible, NameEn = c.NameEn, NoteEn = c.NoteEn };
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

    [StringLength(100, ErrorMessage = "En fazla {1} karakter.")]
    public string? NameEn { get; set; }

    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string? DescriptionEn { get; set; }

    [StringLength(300, ErrorMessage = "En fazla {1} karakter.")]
    public string? IngredientsEn { get; set; }

    public bool TryParsePrice(out decimal? price)
    {
        price = null;
        var text = (Price ?? "").Trim().Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Trim();

        if (text.Length == 0)
        {
            return true;
        }

        // "85", "1.250", "1250" … fiyatlar küsuratsız (en yakın tam liraya yuvarlanır)
        if (CashFormat.TryParseAmount(text, out var value))
        {
            price = MoneyFormat.Whole(value);
            return true;
        }

        if (text == "0")
        {
            price = 0;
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
        IsAvailable = IsAvailable,
        NameEn = NameEn,
        DescriptionEn = DescriptionEn,
        IngredientsEn = IngredientsEn
    };

    public static MenuItemFormModel FromDto(MenuItemDto i) => new()
    {
        CategoryId = i.CategoryId,
        Name = i.Name,
        Description = i.Description,
        Ingredients = i.Ingredients,
        Price = i.Price is decimal p ? MoneyFormat.Input(p) : null,
        Tags = MenuTagInfo.All.Where(t => i.Tags.HasFlag(t.Tag)).Select(t => t.Tag).ToList(),
        IsAvailable = i.IsAvailable,
        NameEn = i.NameEn,
        DescriptionEn = i.DescriptionEn,
        IngredientsEn = i.IngredientsEn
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
