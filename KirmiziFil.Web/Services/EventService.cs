using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Repositories;

namespace KirmiziFil.Web.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;

    public EventService(IEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }

    public Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(int count, string? category = null)
    {
        return _eventRepository.GetUpcomingAsync(DateTime.Now, count, category);
    }
}
