using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IPushDeviceRepository
{
    Task<PushDevice?> GetByEndpointAsync(string endpoint);

    Task<PushDevice?> GetByIdAsync(int id);

    Task<List<PushDevice>> GetForUserAsync(int userId);

    Task<List<PushDevice>> GetForUsersAsync(IEnumerable<int> userIds);

    Task AddAsync(PushDevice device);

    Task SaveAsync();

    Task DeleteAsync(PushDevice device);
}
