using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class RepairListViewModel
{
    /// <summary>null: iptal edilenler dışındaki hepsi.</summary>
    public RepairRequestStatus? Status { get; set; }

    public PagedResultDto<RepairRequestAdminDto> Result { get; set; } = new();

    public IReadOnlyDictionary<RepairRequestStatus, int> Counts { get; set; } = new Dictionary<RepairRequestStatus, int>();

    public int CountOf(RepairRequestStatus status) => Counts.GetValueOrDefault(status);

    public int ActiveCount => Counts.Where(c => c.Key != RepairRequestStatus.Cancelled).Sum(c => c.Value);
}

public class RepairDetailViewModel
{
    public RepairRequestAdminDto Request { get; set; } = new();

    public RepairRequestStatus Status { get; set; }

    public string? AdminNote { get; set; }
}

public static class RepairLabels
{
    public static readonly RepairRequestStatus[] Statuses =
    {
        RepairRequestStatus.New,
        RepairRequestStatus.Contacted,
        RepairRequestStatus.Completed,
        RepairRequestStatus.Cancelled
    };

    public static string Status(RepairRequestStatus status) => status switch
    {
        RepairRequestStatus.New => "Yeni",
        RepairRequestStatus.Contacted => "İletişime geçildi",
        RepairRequestStatus.Completed => "Tamamlandı",
        _ => "İptal"
    };

    public static string BadgeClass(RepairRequestStatus status) => status switch
    {
        RepairRequestStatus.New => "admin-badge--accent",
        RepairRequestStatus.Contacted => "admin-badge--info",
        RepairRequestStatus.Completed => "admin-badge--success",
        _ => "admin-badge--muted"
    };
}
