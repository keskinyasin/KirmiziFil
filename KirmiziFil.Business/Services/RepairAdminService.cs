using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class RepairAdminService : IRepairAdminService
{
    private const int PageSize = 20;

    private readonly IRepairRequestRepository _repository;

    public RepairAdminService(IRepairRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResultDto<RepairRequestAdminDto>> GetPageAsync(RepairRequestStatus? status, int page)
    {
        page = Math.Max(1, page);
        var (items, total) = await _repository.GetPageAsync(status, page, PageSize);

        return new PagedResultDto<RepairRequestAdminDto>
        {
            Items = items.Select(ToDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = PageSize
        };
    }

    public async Task<RepairRequestAdminDto?> GetAsync(int id)
    {
        var request = await _repository.GetByIdAsync(id);
        return request is null ? null : ToDto(request);
    }

    public async Task<bool> UpdateAsync(int id, RepairRequestStatus status, string? adminNote)
    {
        var request = await _repository.GetByIdAsync(id);

        if (request is null)
        {
            return false;
        }

        request.Status = status;
        request.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
        await _repository.SaveAsync(request);
        return true;
    }

    public async Task<IReadOnlyDictionary<RepairRequestStatus, int>> CountByStatusAsync()
    {
        return await _repository.CountByStatusAsync();
    }

    private static RepairRequestAdminDto ToDto(RepairRequest r) => new()
    {
        Id = r.Id,
        FullName = r.FullName,
        Email = r.Email,
        Phone = r.Phone,
        ItemCategory = r.ItemCategory,
        ItemName = r.ItemName,
        ProblemDescription = r.ProblemDescription,
        Status = r.Status,
        AdminNote = r.AdminNote,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
        EventId = r.EventId,
        EventTitle = r.Event?.Title,
        EventDate = r.Event?.StartDate
    };
}
