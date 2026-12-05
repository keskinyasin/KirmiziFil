namespace KirmiziFil.Entities;

/// <summary>
/// Sitedeki düzenlenebilir bir metin (slogan, başlık, açıklama…).
/// Yalnızca admin panelinden değiştirilen metinler saklanır; değeri olmayan anahtarlar
/// Business katmanındaki varsayılan metni kullanır.
/// </summary>
public class SiteContent : BaseEntity
{
    /// <summary>Örn. "home.hero.description"</summary>
    public string Key { get; set; } = "";

    public string Value { get; set; } = "";

    public DateTime? UpdatedAt { get; set; }
}
