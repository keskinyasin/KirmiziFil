using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface ISiteContentService
{
    /// <summary>Sayfalarda kullanılan metinler (önbellekten).</summary>
    Task<SiteTextsDto> GetTextsAsync();

    /// <summary>Admin paneli için tüm düzenlenebilir metinler, tanım sırasıyla.</summary>
    Task<IReadOnlyList<SiteContentItemDto>> GetItemsAsync();

    /// <summary>
    /// Metni kaydeder. Boş ya da varsayılanla aynı değer kaydı siler (metin varsayılana döner).
    /// Bilinmeyen anahtar için false döner.
    /// </summary>
    Task<bool> UpdateAsync(string key, string? value);
}
