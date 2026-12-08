using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Atölyelerin panelden yönetimi; blogla aynı onay akışı.</summary>
public interface IWorkshopAdminService
{
    Task<IReadOnlyList<WorkshopAdminListItemDto>> GetAllAsync(ContentActorDto actor, WorkshopKind kind = WorkshopKind.Workshop);

    Task<WorkshopEditorDto?> GetForEditAsync(int id, ContentActorDto actor);

    Task<OperationResultDto> CreateAsync(WorkshopEditDto dto, ContentSaveAction action, ContentActorDto actor);

    Task<OperationResultDto> UpdateAsync(int id, WorkshopEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor);

    Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor);

    Task<int> CountPendingReviewAsync(WorkshopKind kind = WorkshopKind.Workshop);
}
