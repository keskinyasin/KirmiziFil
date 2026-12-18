namespace KirmiziFil.Entities;

/// <summary>
/// Panelden değiştirilen site görseli (logo, site simgesi, paylaşım görseli, ana sayfa ve sayfa başlığı görselleri).
/// Kayıt yoksa varsayılan görsel kullanılır. Anahtarlar SiteImageKeys kataloğundadır.
/// </summary>
public class SiteImage : BaseEntity
{
    /// <summary>Örn. "logo", "home.hero", "hero.tamir"</summary>
    public string Key { get; set; } = "";

    /// <summary>Örn. "/uploads/site/2026/12/….png". Site simgesinde 512 px'lik dosya; diğer boyutlar aynı adla (-32, -180…).</summary>
    public string Url { get; set; } = "";

    public DateTime? UpdatedAt { get; set; }
}
