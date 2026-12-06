using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Blog yazılarının panelden yönetimi ve onay akışı:
/// editör yazar ve onaya gönderir; yönetici onaylayıp yayınlar ya da düzeltme ister.
/// Yayındaki yazıları yalnızca yönetici düzenleyebilir.
/// </summary>
public interface IBlogAdminService
{
    Task<IReadOnlyList<BlogPostAdminListItemDto>> GetAllAsync(ContentActorDto actor);

    /// <summary>Yazı yoksa null. Kullanıcının düzenleme yetkisi CanEdit ile döner.</summary>
    Task<BlogPostEditorDto?> GetForEditAsync(int id, ContentActorDto actor);

    /// <summary>Taslaklar dahil kullanılmış kategoriler (öneri listesi için).</summary>
    Task<IReadOnlyList<string>> GetCategoriesAsync();

    /// <summary>Başarılıysa sonuçta yeni yazının Id'si döner.</summary>
    Task<OperationResultDto> CreateAsync(BlogPostEditDto dto, ContentSaveAction action, ContentActorDto actor);

    Task<OperationResultDto> UpdateAsync(int id, BlogPostEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor);

    Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor);

    /// <summary>Onay bekleyen yazı sayısı (yönetici menüsündeki sayaç).</summary>
    Task<int> CountPendingReviewAsync();
}
