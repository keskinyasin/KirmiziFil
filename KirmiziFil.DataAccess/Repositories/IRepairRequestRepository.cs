using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IRepairRequestRepository
{
    Task AddAsync(RepairRequest request);
}
