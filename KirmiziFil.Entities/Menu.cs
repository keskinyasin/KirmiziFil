namespace KirmiziFil.Entities;

/// <summary>Vegan menüde bir başlık: Çorbalar, Salatalar, Ana yemekler…</summary>
public class MenuCategory : BaseEntity
{
    public string Name { get; set; } = "";

    /// <summary>Başlığın altında kısa not, örn. "Her gün taze, mevsim sebzeleriyle".</summary>
    public string? Note { get; set; }

    public string? NameEn { get; set; }

    public string? NoteEn { get; set; }

    /// <summary>Renk: red, green, yellow, blue, petrol, cream.</summary>
    public string Color { get; set; } = "green";

    public int SortOrder { get; set; }

    /// <summary>Sitede görünsün mü (mevsimlik başlıklar gizlenebilir).</summary>
    public bool IsVisible { get; set; } = true;

    public List<MenuItem> Items { get; set; } = new();
}

/// <summary>Menüdeki bir yemek ya da içecek.</summary>
public class MenuItem : BaseEntity
{
    public int CategoryId { get; set; }

    public MenuCategory? Category { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    /// <summary>İçindekiler, örn. "Kırmızı mercimek, havuç, soğan, kimyon".</summary>
    public string? Ingredients { get; set; }

    public string? NameEn { get; set; }

    public string? DescriptionEn { get; set; }

    public string? IngredientsEn { get; set; }

    /// <summary>Boşsa fiyat yazılmaz.</summary>
    public decimal? Price { get; set; }

    public MenuTags Tags { get; set; }

    /// <summary>false: "Bugün yok" — silinmez, sitede soluk görünür.</summary>
    public bool IsAvailable { get; set; } = true;

    public int SortOrder { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Yemeğin özellikleri ve alerjenleri.</summary>
[Flags]
public enum MenuTags
{
    None = 0,
    GlutenFree = 1,
    ContainsGluten = 2,
    ContainsNuts = 4,
    ContainsPeanuts = 8,
    ContainsSoy = 16,
    ContainsSesame = 32,
    ContainsMustard = 64,
    ContainsCelery = 128,
    Spicy = 256,
    NoAddedSugar = 512,
    Raw = 1024,
    Seasonal = 2048
}
