using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IWorkshopService
{
    /// <summary>Kaydı hâlâ açık olan atölyeler, ilk oturum tarihine göre sıralı.</summary>
    Task<IReadOnlyList<WorkshopDto>> GetOpenWorkshopsAsync();

    Task<WorkshopDto?> GetBySlugAsync(string slug);

    Task<RegistrationResult> RegisterAsync(string slug, RegistrationRequestDto request);
}
