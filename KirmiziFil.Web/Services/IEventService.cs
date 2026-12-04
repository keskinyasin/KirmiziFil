using KirmiziFil.Web.Entities;
using KirmiziFil.Web.ViewModels;

namespace KirmiziFil.Web.Services;

public interface IEventService
{
    Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(int count, string? category = null);

    Task<Event?> GetBySlugAsync(string slug);

    Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> eventIds);

    /// <summary>Etkinlik başlamadıysa ve katılım için form gerekiyorsa true.</summary>
    bool IsRegistrationOpen(Event ev);

    Task<RegistrationResult> RegisterAsync(Event ev, RegistrationFormModel form);
}
