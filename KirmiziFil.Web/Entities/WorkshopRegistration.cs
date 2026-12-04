namespace KirmiziFil.Web.Entities;

public class WorkshopRegistration : BaseEntity
{
    public int WorkshopId { get; set; }

    public Workshop? Workshop { get; set; }

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    public string? Phone { get; set; }

    public string? Note { get; set; }

    public WorkshopRegistrationStatus Status { get; set; }

    public DateTime ConsentGivenAt { get; set; }
}

public enum WorkshopRegistrationStatus
{
    Confirmed,
    Waitlisted,
    Cancelled
}
