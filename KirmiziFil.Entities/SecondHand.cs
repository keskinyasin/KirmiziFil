namespace KirmiziFil.Entities;

public enum SecondHandStatus
{
    /// <summary>Satışta: sitede görünür, "Ayırt / sor" açık.</summary>
    Available = 0,

    /// <summary>Biri ayırttı: sitede "Ayırtıldı" etiketiyle görünür.</summary>
    Reserved = 1,

    /// <summary>Satıldı: sitede bir süre "Satıldı" olarak görünür, sonra listeden düşer.</summary>
    Sold = 2,

    /// <summary>Sitede görünmez (taslak ya da kaldırıldı).</summary>
    Hidden = 3
}

/// <summary>İkinci el vitrinindeki bir ürün. Satış mekânda yapılır; site yalnızca gösterir ve ayırtmaya yönlendirir.</summary>
public class SecondHandItem : BaseEntity, IHasCoverImage
{
    public string Title { get; set; } = "";
    public string? TitleEn { get; set; }

    public string? Description { get; set; }
    public string? DescriptionEn { get; set; }

    /// <summary>Kıyafet, Ev eşyası, Kitap…</summary>
    public string Category { get; set; } = "";

    /// <summary>Beden ya da ölçü (isteğe bağlı): "M", "38", "40×60 cm".</summary>
    public string? Size { get; set; }

    /// <summary>Yeni gibi, Az kullanılmış, Kullanılmış, Onarım gerekiyor.</summary>
    public string? Condition { get; set; }

    /// <summary>Boşsa sitede "Fiyat için sor" yazar.</summary>
    public decimal? Price { get; set; }

    public SecondHandStatus Status { get; set; } = SecondHandStatus.Available;

    public DateTime? ReservedAt { get; set; }
    public DateTime? SoldAt { get; set; }

    /// <summary>Ekip notu (yalnızca panelde): kim ayırttı, ne zaman alacak.</summary>
    public string? AdminNote { get; set; }

    public string? ImageUrl { get; set; }
    public bool ImageContain { get; set; }
    public string? ImageFocus { get; set; }

    public int CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public enum DonationStatus
{
    New = 0,
    Contacted = 1,
    Received = 2,
    Declined = 3
}

/// <summary>Sitedeki "Bağışlamak istiyorum" formundan gelen başvuru (kişisel veri).</summary>
public class SecondHandDonation : BaseEntity
{
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Ne bağışlanacak (tür).</summary>
    public string ItemKind { get; set; } = "";

    /// <summary>Açıklama: ne, kaç parça, durumu.</summary>
    public string Description { get; set; } = "";

    /// <summary>İsteğe bağlı fotoğraf; App_Data altında saklanır, yalnızca panelden açılır.</summary>
    public string? PhotoPath { get; set; }

    public DonationStatus Status { get; set; } = DonationStatus.New;

    public string? AdminNote { get; set; }

    public DateTime ConsentGivenAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
