using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Blog yazılarının panelden yönetimi ve onay akışı:
/// editör yazar ve onaya gönderir; yönetici onaylayıp yayınlar ya da düzeltme ister.
/// Yayındaki yazıları yalnızca yönetici düzenleyebilir.
/// </summary>
public interface IBlogAdminService
{
    Task<IReadOnlyList<BlogPostAdminListItemDto>> GetAllAsync(BlogActorDto actor);

    /// <summary>Yazı yoksa null. Kullanıcının düzenleme yetkisi CanEdit ile döner.</summary>
    Task<BlogPostEditorDto?> GetForEditAsync(int id, BlogActorDto actor);

    /// <summary>Taslaklar dahil kullanılmış kategoriler (öneri listesi için).</summary>
    Task<IReadOnlyList<string>> GetCategoriesAsync();

    /// <summary>Başarılıysa sonuçta yeni yazının Id'si döner.</summary>
    Task<OperationResultDto> CreateAsync(BlogPostEditDto dto, BlogSaveAction action, BlogActorDto actor);

    Task<OperationResultDto> UpdateAsync(int id, BlogPostEditDto dto, BlogSaveAction action, string? reviewNote, BlogActorDto actor);

    Task<OperationResultDto> DeleteAsync(int id, BlogActorDto actor);

    /// <summary>Onay bekleyen yazı sayısı (yönetici menüsündeki sayaç).</summary>
    Task<int> CountPendingReviewAsync();
}
