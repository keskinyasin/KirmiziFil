using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class SecondHandItemDto
{
    public int Id { get; set; }

    /// <summary>Sitede dile göre seçilmiş başlık ve açıklama (panelde her zaman Türkçe).</summary>
    public string Title { get; set; } = "";
    public string? Description { get; set; }

    /// <summary>Panel için ham İngilizce.</summary>
    public string? TitleEn { get; set; }
    public string? DescriptionEn { get; set; }

    public string Category { get; set; } = "";
    public string? Size { get; set; }
    public string? Condition { get; set; }
    public decimal? Price { get; set; }
    public SecondHandStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReservedAt { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? AdminNote { get; set; }

    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }
    public string? ImageFocus { get; set; }

    /// <summary>Sitede EN seçili ama İngilizcesi yazılmamış.</summary>
    public bool IsTurkishOnly { get; set; }
}

public class SecondHandItemEditDto
{
    public string Title { get; set; } = "";
    public string? TitleEn { get; set; }
    public string? Description { get; set; }
    public string? DescriptionEn { get; set; }
    public string Category { get; set; } = "";
    public string? Size { get; set; }
    public string? Condition { get; set; }
    public decimal? Price { get; set; }
    public SecondHandStatus Status { get; set; } = SecondHandStatus.Available;
    public string? AdminNote { get; set; }
    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }
    public string? ImageFocus { get; set; }
}

public class SecondHandDonationCreateDto
{
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string ItemKind { get; set; } = "";
    public string Description { get; set; } = "";
    public string? PhotoPath { get; set; }
}

public class SecondHandDonationDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string ItemKind { get; set; } = "";
    public string Description { get; set; } = "";
    public string? PhotoPath { get; set; }
    public DonationStatus Status { get; set; }
    public string? AdminNote { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public static class SecondHandLabels
{
    public static string Status(SecondHandStatus status) => status switch
    {
        SecondHandStatus.Available => "Satışta",
        SecondHandStatus.Reserved => "Ayırtıldı",
        SecondHandStatus.Sold => "Satıldı",
        SecondHandStatus.Hidden => "Gizli",
        _ => status.ToString()
    };

    public static string Donation(DonationStatus status) => status switch
    {
        DonationStatus.New => "Yeni",
        DonationStatus.Contacted => "Görüşüldü",
        DonationStatus.Received => "Alındı",
        DonationStatus.Declined => "Uygun değil",
        _ => status.ToString()
    };
}
