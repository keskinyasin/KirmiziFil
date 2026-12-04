using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public class RepairService : IRepairService
{
    private static readonly string[] Categories =
    [
        "Elektronik",
        "Küçük Ev Aleti",
        "Tekstil / Giysi",
        "Mobilya",
        "Bisiklet",
        "Oyuncak",
        "Diğer"
    ];

    private readonly IRepairRequestRepository _repairRequestRepository;
    private readonly IEventRepository _eventRepository;

    public RepairService(
        IRepairRequestRepository repairRequestRepository,
        IEventRepository eventRepository)
    {
        _repairRequestRepository = repairRequestRepository;
        _eventRepository = eventRepository;
    }

    public IReadOnlyList<string> ItemCategories => Categories;

    public async Task CreateRequestAsync(RepairRequestCreateDto request)
    {
        if (!Categories.Contains(request.ItemCategory))
        {
            throw new ArgumentException("Geçersiz kategori.", nameof(request));
        }

        int? eventId = null;

        if (request.EventId is int id &&
            await _eventRepository.IsUpcomingInCategoryAsync(id, DateTime.Now, EventCategories.Repair))
        {
            eventId = id;
        }

        var entity = new RepairRequest
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            ItemCategory = request.ItemCategory,
            ItemName = request.ItemName.Trim(),
            ProblemDescription = request.ProblemDescription.Trim(),
            EventId = eventId,
            ConsentGivenAt = DateTime.Now
        };

        await _repairRequestRepository.AddAsync(entity);
    }
}
