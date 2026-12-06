using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Etkinliklerin panelden yönetimi; blogla aynı onay akışı.</summary>
public interface IEventAdminService
{
    Task<IReadOnlyList<EventAdminListItemDto>> GetAllAsync(ContentActorDto actor);

    Task<EventEditorDto?> GetForEditAsync(int id, ContentActorDto actor);

    Task<IReadOnlyList<string>> GetCategoriesAsync();

    Task<OperationResultDto> CreateAsync(EventEditDto dto, ContentSaveAction action, ContentActorDto actor);

    Task<OperationResultDto> UpdateAsync(int id, EventEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor);

    Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor);

    Task<int> CountPendingReviewAsync();
}
