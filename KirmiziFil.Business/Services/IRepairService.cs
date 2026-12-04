using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface IRepairService
{
    IReadOnlyList<string> ItemCategories { get; }

    Task CreateRequestAsync(RepairRequestCreateDto request);
}
