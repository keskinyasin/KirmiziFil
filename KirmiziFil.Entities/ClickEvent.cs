namespace KirmiziFil.Entities;

/// <summary>İşaretli bir butona/bağlantıya tıklama (data-track). CreatedAt tıklama zamanıdır.</summary>
public class ClickEvent : BaseEntity
{
    /// <summary>Örn. "hero-primary", "newsletter-submit"</summary>
    public string Name { get; set; } = "";

    /// <summary>Tıklamanın yapıldığı sayfa.</summary>
    public string Path { get; set; } = "";

    public string VisitorHash { get; set; } = "";
}
