using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class MenuCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Note { get; set; }
    public string Color { get; set; } = "green";
    public bool IsVisible { get; set; }

    /// <summary>Panel için ham İngilizce metinler (sitede Name/Note zaten dile göre seçilir).</summary>
    public string? NameEn { get; set; }
    public string? NoteEn { get; set; }
    public List<MenuItemDto> Items { get; set; } = new();

    /// <summary>Sayfa içi bağlantı, örn. "ana-yemekler".</summary>
    public string Anchor => MenuText.Anchor(Name, Id);
}

public class MenuItemDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Ingredients { get; set; }
    public decimal? Price { get; set; }
    public MenuTags Tags { get; set; }
    public bool IsAvailable { get; set; }

    /// <summary>Panel için ham İngilizce metinler.</summary>
    public string? NameEn { get; set; }
    public string? DescriptionEn { get; set; }
    public string? IngredientsEn { get; set; }

    public IEnumerable<MenuTagInfo> TagInfos => MenuTagInfo.All.Where(t => Tags.HasFlag(t.Tag));
}

public class MenuCategoryEditDto
{
    public string Name { get; set; } = "";
    public string? Note { get; set; }
    public string Color { get; set; } = "green";
    public bool IsVisible { get; set; } = true;
    public string? NameEn { get; set; }
    public string? NoteEn { get; set; }
}

public class MenuItemEditDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Ingredients { get; set; }
    public decimal? Price { get; set; }
    public MenuTags Tags { get; set; }
    public bool IsAvailable { get; set; } = true;
    public string? NameEn { get; set; }
    public string? DescriptionEn { get; set; }
    public string? IngredientsEn { get; set; }
}

/// <summary>Etiketin adı ve türü: alerjen uyarısı mı, özellik mi.</summary>
public record MenuTagInfo(MenuTags Tag, string Name, bool IsAllergen)
{
    public static readonly IReadOnlyList<MenuTagInfo> All =
    [
        new(MenuTags.GlutenFree, "Glutensiz", false),
        new(MenuTags.Spicy, "Acılı", false),
        new(MenuTags.Raw, "Çiğ", false),
        new(MenuTags.NoAddedSugar, "Şeker eklenmemiş", false),
        new(MenuTags.Seasonal, "Mevsimlik", false),
        new(MenuTags.ContainsGluten, "Gluten içerir", true),
        new(MenuTags.ContainsNuts, "Kuruyemiş içerir", true),
        new(MenuTags.ContainsPeanuts, "Yer fıstığı içerir", true),
        new(MenuTags.ContainsSoy, "Soya içerir", true),
        new(MenuTags.ContainsSesame, "Susam içerir", true),
        new(MenuTags.ContainsMustard, "Hardal içerir", true),
        new(MenuTags.ContainsCelery, "Kereviz içerir", true)
    ];
}

/// <summary>Başlık renkleri (Kırmızı Fil paleti).</summary>
public static class MenuColors
{
    public static readonly IReadOnlyList<(string Key, string Name, string Hex)> All =
    [
        ("green", "Yeşil", "#4F8065"),
        ("yellow", "Hardal", "#C9971F"),
        ("red", "Kırmızı", "#C94F3D"),
        ("blue", "Mavi", "#3D6BA3"),
        ("petrol", "Petrol", "#1C403D"),
        ("cream", "Krem", "#EFD19B")
    ];

    public static bool IsValid(string? key) => All.Any(c => c.Key == key);
}

public static class MenuText
{
    /// <summary>"Ana Yemekler" → "ana-yemekler" (Türkçe harfler sadeleşir).</summary>
    public static string Anchor(string name, int id)
    {
        var map = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var chars = name.ToLower(new System.Globalization.CultureInfo("tr-TR"))
            .Select(c => map.TryGetValue(c, out var r) ? r : c)
            .Select(c => char.IsLetterOrDigit(c) && c < 128 ? c : '-')
            .ToArray();
        var slug = string.Join("-", new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? $"baslik-{id}" : slug;
    }
}
