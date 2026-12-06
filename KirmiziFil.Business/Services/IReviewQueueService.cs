using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>
/// Yöneticinin onay kutusu: onaya gönderilmiş blog yazıları, atölyeler, etkinlikler ve paylaşım paketleri.
/// Telefondan da hızlıca önizleyip onaylamak, düzeltme istemek ya da silmek için.
/// </summary>
public interface IReviewQueueService
{
    Task<IReadOnlyList<ReviewQueueItemDto>> GetPendingAsync();

    Task<int> CountPendingAsync();

    Task<ReviewPreviewDto?> GetPreviewAsync(ShareTarget target, int id);

    Task<OperationResultDto> ApproveAsync(ShareTarget target, int id, ContentActorDto actor);

    Task<OperationResultDto> RequestChangesAsync(ShareTarget target, int id, string? note, ContentActorDto actor);

    /// <summary>İçeriği siler (kurallar her bölümün kendi silme kurallarıdır) ve paylaşım taslağını da kaldırır.</summary>
    Task<OperationResultDto> DeleteAsync(ShareTarget target, int id, ContentActorDto actor);
}
