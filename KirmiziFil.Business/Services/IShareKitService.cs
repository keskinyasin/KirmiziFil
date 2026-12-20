using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Blog yazısı, atölye ve etkinlik için sosyal medya paylaşım paketi.
/// Elle yapılan değişiklikler paylaşım taslağında tutulur; editörünkiler yönetici onayıyla kullanılır.
/// </summary>
public interface IShareKitService
{
    /// <param name="baseUrl">Sitenin adresi, örn. https://kirmizifil.com</param>
    /// <param name="english">İngilizce yazılar (otomatik; kaydedilmez, görünüm Türkçe taslaktan).</param>
    Task<ShareKitDto?> GetAsync(ShareTarget target, int id, string baseUrl, bool english = false);

    /// <summary>
    /// Kaydet / onaya gönder / onayla / düzeltme iste / otomatiğe dön.
    /// Düzenleme izni çağıran tarafta denetlenir; onay işlemleri yalnızca yöneticiye açıktır.
    /// </summary>
    Task<OperationResultDto> SaveAsync(
        ShareTarget target, int id, ShareKitEditDto dto, ShareSaveAction action, string? reviewNote,
        string baseUrl, ContentActorDto actor);
}
