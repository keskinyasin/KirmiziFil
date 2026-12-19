using System.ComponentModel.DataAnnotations;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class SecondHandItemFormModel
{
    [Display(Name = "Ürün adı")]
    [Required(ErrorMessage = "Ürünün adını yaz.")]
    [StringLength(120, ErrorMessage = "En fazla {1} karakter.")]
    public string Title { get; set; } = "";

    [Display(Name = "Açıklama")]
    [StringLength(1000, ErrorMessage = "En fazla {1} karakter.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Bir kategori seç ya da yaz.")]
    [StringLength(60, ErrorMessage = "En fazla {1} karakter.")]
    public string Category { get; set; } = "";

    [Display(Name = "Beden / ölçü")]
    [StringLength(40, ErrorMessage = "En fazla {1} karakter.")]
    public string? Size { get; set; }

    public string? Condition { get; set; }

    /// <summary>"250", "1.250,50"; boşsa sitede "Fiyat için sor".</summary>
    [StringLength(20)]
    public string? Price { get; set; }

    public SecondHandStatus Status { get; set; } = SecondHandStatus.Available;

    [StringLength(500, ErrorMessage = "En fazla {1} karakter.")]
    public string? AdminNote { get; set; }

    [StringLength(300)]
    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }

    [StringLength(20)]
    public string? ImageFocus { get; set; }

    [StringLength(120, ErrorMessage = "En fazla {1} karakter.")]
    public string? TitleEn { get; set; }

    [StringLength(1000, ErrorMessage = "En fazla {1} karakter.")]
    public string? DescriptionEn { get; set; }

    public static SecondHandItemFormModel FromDto(SecondHandItemDto i) => new()
    {
        Title = i.Title,
        Description = i.Description,
        Category = i.Category,
        Size = i.Size,
        Condition = i.Condition,
        Price = i.Price is decimal p ? MoneyFormat.Input(p) : null,
        Status = i.Status,
        AdminNote = i.AdminNote,
        ImageUrl = i.ImageUrl,
        ImageContain = i.ImageContain,
        ImageFocus = i.ImageFocus,
        TitleEn = i.TitleEn,
        DescriptionEn = i.DescriptionEn
    };

    public SecondHandItemEditDto ToDto(decimal? price) => new()
    {
        Title = Title,
        Description = Description,
        Category = Category,
        Size = Size,
        Condition = Condition,
        Price = MoneyFormat.Whole(price),
        Status = Status,
        AdminNote = AdminNote,
        ImageUrl = ImageUrl,
        ImageContain = ImageContain,
        ImageFocus = ImageFocus,
        TitleEn = TitleEn,
        DescriptionEn = DescriptionEn
    };
}

public class SecondHandItemEditViewModel
{
    public int? Id { get; set; }
    public SecondHandItemFormModel Form { get; set; } = new();
    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Conditions { get; set; } = Array.Empty<string>();
    public DateTime? CreatedAt { get; set; }
    public DateTime? SoldAt { get; set; }
}

public class SecondHandListViewModel
{
    public List<SecondHandItemDto> Items { get; set; } = new();

    /// <summary>null: satışta + ayırtılmış.</summary>
    public SecondHandStatus? Status { get; set; }
    public Dictionary<SecondHandStatus, int> Counts { get; set; } = new();
    public int NewDonations { get; set; }
}

public class DonationListViewModel
{
    public List<SecondHandDonationDto> Items { get; set; } = new();
    public DonationStatus? Status { get; set; }
    public Dictionary<DonationStatus, int> Counts { get; set; } = new();
}

/// <summary>Panelde durum rozetleri ve hızlı durum düğmeleri.</summary>
public static class SecondHandStatusInfo
{
    public const int SoldDays = 14;

    public static string Badge(SecondHandStatus status) => status switch
    {
        SecondHandStatus.Available => "admin-badge--success",
        SecondHandStatus.Reserved => "admin-badge--accent",
        SecondHandStatus.Sold => "admin-badge--info",
        _ => "admin-badge--muted"
    };

    /// <summary>Listede gösterilecek hızlı düğmeler: hedef durum, yazı, düğme sınıfı.</summary>
    public static IEnumerable<(SecondHandStatus Target, string Label, string Css)> Actions(SecondHandStatus current) => current switch
    {
        SecondHandStatus.Available =>
        [
            (SecondHandStatus.Sold, "Satıldı", "btn--primary"),
            (SecondHandStatus.Reserved, "Ayırtıldı", "btn--outline")
        ],
        SecondHandStatus.Reserved =>
        [
            (SecondHandStatus.Sold, "Satıldı", "btn--primary"),
            (SecondHandStatus.Available, "Ayırtma bitti", "btn--text")
        ],
        SecondHandStatus.Sold => [(SecondHandStatus.Available, "Tekrar satışta", "btn--text")],
        _ => [(SecondHandStatus.Available, "Vitrine koy", "btn--outline")]
    };
}
