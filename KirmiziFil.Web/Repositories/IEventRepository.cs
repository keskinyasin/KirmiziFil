using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Repositories;

public interface IEventRepository
{
    Task<IReadOnlyList<Event>> GetUpcomingAsync(DateTime from, int count);
}
