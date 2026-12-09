using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IRepairRequestRepository
{
    Task AddAsync(RepairRequest request);

    /// <summary>En yeni önce. status null ise iptal edilenler dışındaki hepsi.</summary>
    Task<(List<RepairRequest> Items, int TotalCount)> GetPageAsync(RepairRequestStatus? status, int page, int pageSize);

    /// <summary>Bağlı etkinlikle birlikte (değişiklik takibi açık).</summary>
    Task<RepairRequest?> GetByIdAsync(int id);

    Task SaveAsync(RepairRequest request);

    Task<Dictionary<RepairRequestStatus, int>> CountByStatusAsync();
}
