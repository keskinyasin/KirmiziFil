using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Services;

public interface IEventService
{
    Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(int count, string? category = null);
}
