namespace KirmiziFil.Web.Entities;

public class RepairRequest : BaseEntity
{
    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    public string? Phone { get; set; }

    public string ItemCategory { get; set; } = "";

    public string ItemName { get; set; } = "";

    public string ProblemDescription { get; set; } = "";

    public int? EventId { get; set; }

    public Event? Event { get; set; }

    public RepairRequestStatus Status { get; set; } = RepairRequestStatus.New;

    public DateTime ConsentGivenAt { get; set; }
}

public enum RepairRequestStatus
{
    New,
    Contacted,
    Completed,
    Cancelled
}
