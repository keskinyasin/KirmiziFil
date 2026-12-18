namespace KirmiziFil.Dto;

/// <summary>Panelde değiştirilebilen bir görselin tanımı.</summary>
/// <param name="Key">Örn. "logo", "home.card.repair", "hero.tamir"</param>
/// <param name="DefaultUrl">Değiştirilmemişse kullanılan görsel; null: görsel yok (yalnızca değiştirilince görünür) ya da yerleşik çizim (logo).</param>
/// <param name="Kind">Yükleme türü: Photo, Logo (şeffaf PNG önerilir), Icon (kare; boyutlar üretilir).</param>
public sealed record SiteImageDefinition(string Key, string Group, string Label, string Hint, string? DefaultUrl, SiteImageKind Kind = SiteImageKind.Photo);

public enum SiteImageKind
{
    Photo,
    Logo,
    Icon
}

/// <summary>Sitede kullanılan görseller (önbellekten): değiştirilmişse yüklenen, değilse varsayılan.</summary>
public class SiteImagesDto
{
    private readonly IReadOnlyDictionary<string, string> _custom;
    private readonly IReadOnlyDictionary<string, string?> _defaults;

    public SiteImagesDto(IReadOnlyDictionary<string, string> custom, IReadOnlyDictionary<string, string?> defaults)
    {
        _custom = custom;
        _defaults = defaults;
    }

    /// <summary>Panelden değiştirildi mi?</summary>
    public bool IsCustom(string key) => _custom.ContainsKey(key);

    /// <summary>Görselin adresi: değiştirilmişse yüklenen, değilse varsayılan (yoksa null).</summary>
    public string? Url(string key) =>
        _custom.TryGetValue(key, out var url) ? url : _defaults.TryGetValue(key, out var fallback) ? fallback : null;

    /// <summary>Site simgesinin istenen boyutu (yüklenmediyse yerleşik /icons/… dosyaları).</summary>
    public string Icon(int size, bool maskable = false)
    {
        if (_custom.TryGetValue("icon", out var url) && url.EndsWith("-512.png", StringComparison.OrdinalIgnoreCase))
        {
            return url[..^"512.png".Length] + (maskable ? "maskable-512.png" : $"{size}.png");
        }

        return maskable ? "/icons/icon-maskable-512.png" : size switch
        {
            16 => "/icons/favicon-16.png",
            32 => "/icons/favicon-32.png",
            180 => "/icons/icon-180.png",
            192 => "/icons/icon-192.png",
            _ => "/icons/icon-512.png"
        };
    }
}
