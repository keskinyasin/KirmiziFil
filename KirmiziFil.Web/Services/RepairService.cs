using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Repositories;
using KirmiziFil.Web.ViewModels;

namespace KirmiziFil.Web.Services;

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

    public async Task CreateRequestAsync(RepairRequestFormModel form)
    {
        if (!Categories.Contains(form.ItemCategory))
        {
            throw new ArgumentException("Geçersiz kategori.", nameof(form));
        }

        int? eventId = null;

        if (form.EventId is int id &&
            await _eventRepository.IsUpcomingInCategoryAsync(id, DateTime.Now, EventCategories.Repair))
        {
            eventId = id;
        }

        var request = new RepairRequest
        {
            FullName = form.FullName.Trim(),
            Email = form.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            ItemCategory = form.ItemCategory,
            ItemName = form.ItemName.Trim(),
            ProblemDescription = form.ProblemDescription.Trim(),
            EventId = eventId,
            ConsentGivenAt = DateTime.Now
        };

        await _repairRequestRepository.AddAsync(request);
    }
}
