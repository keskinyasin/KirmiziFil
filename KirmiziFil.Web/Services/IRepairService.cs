using KirmiziFil.Web.ViewModels;

namespace KirmiziFil.Web.Services;

public interface IRepairService
{
    IReadOnlyList<string> ItemCategories { get; }

    Task CreateRequestAsync(RepairRequestFormModel form);
}
