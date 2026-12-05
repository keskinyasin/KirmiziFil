namespace KirmiziFil.Entities;

/// <summary>
/// Bir sayfa görüntüleme. Kişisel veri tutulmaz: IP ve tarayıcı bilgisi yalnızca o güne
/// özel, bellekte duran rastgele bir anahtarla özetlenir (VisitorHash); ertesi gün aynı kişi
/// farklı bir değer üretir ve geriye doğru eşleştirilemez. CreatedAt görüntüleme zamanıdır.
/// </summary>
public class PageView : BaseEntity
{
    /// <summary>Sorgu dizesi olmadan, küçük harf: "/blog/onarim-kulturu"</summary>
    public string Path { get; set; } = "";

    /// <summary>Günlük anonim ziyaretçi özeti (SHA-256, hex).</summary>
    public string VisitorHash { get; set; } = "";

    public DeviceType Device { get; set; }

    /// <summary>"Doğrudan", "Google", "Instagram", "Site içi"… </summary>
    public string Source { get; set; } = "";
}

public enum DeviceType
{
    Desktop,
    Mobile,
    Tablet
}
