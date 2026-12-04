using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Repositories;

public interface IRepairRequestRepository
{
    Task AddAsync(RepairRequest request);
}
