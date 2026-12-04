using KirmiziFil.Web.Entities;
using KirmiziFil.Web.ViewModels;

namespace KirmiziFil.Web.Services;

public interface IWorkshopService
{
    Task<IReadOnlyList<Workshop>> GetOpenWorkshopsAsync();

    Task<Workshop?> GetBySlugAsync(string slug);

    Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> workshopIds);

    bool IsRegistrationOpen(Workshop workshop);

    Task<RegistrationResult> RegisterAsync(Workshop workshop, RegistrationFormModel form);
}
