using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Repair başvurularının panelden takibi (kişisel veri: yöneticiler ve izni olan editörler).</summary>
public interface IRepairAdminService
{
    Task<PagedResultDto<RepairRequestAdminDto>> GetPageAsync(RepairRequestStatus? status, int page);

    Task<RepairRequestAdminDto?> GetAsync(int id);

    Task<bool> UpdateAsync(int id, RepairRequestStatus status, string? adminNote);

    Task<IReadOnlyDictionary<RepairRequestStatus, int>> CountByStatusAsync();
}
