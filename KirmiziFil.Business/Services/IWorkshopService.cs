using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public interface IWorkshopService
{
    /// <summary>Kaydı hâlâ açık olan atölyeler (ya da kurslar), ilk oturum tarihine göre sıralı.</summary>
    Task<IReadOnlyList<WorkshopDto>> GetOpenWorkshopsAsync(WorkshopKind kind = WorkshopKind.Workshop);

    Task<WorkshopDto?> GetBySlugAsync(string slug, WorkshopKind kind = WorkshopKind.Workshop);

    Task<RegistrationResult> RegisterAsync(string slug, RegistrationRequestDto request, WorkshopKind kind = WorkshopKind.Workshop);
}
