using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface ISiteContentService
{
    /// <summary>
    /// Sayfalarda kullanılan metinler (önbellekten), isteğin diline göre: İngilizce seçiliyse
    /// İngilizcesi (panelden değiştirilmiş ya da varsayılan), yoksa Türkçesi.
    /// </summary>
    Task<SiteTextsDto> GetTextsAsync();

    /// <summary>Bir metnin Türkçesi ve İngilizcesi (dil seçiminden bağımsız; İngilizcesi yoksa Türkçesi).</summary>
    Task<(string Turkish, string English)> GetBothAsync(string key);

    /// <summary>Admin paneli için tüm düzenlenebilir metinler, tanım sırasıyla. english: İngilizce değerler.</summary>
    Task<IReadOnlyList<SiteContentItemDto>> GetItemsAsync(bool english = false);

    /// <summary>
    /// Metni kaydeder. Boş ya da varsayılanla aynı değer kaydı siler (metin varsayılana döner).
    /// Bilinmeyen anahtar için false döner.
    /// </summary>
    Task<bool> UpdateAsync(string key, string? value, bool english = false);
}
