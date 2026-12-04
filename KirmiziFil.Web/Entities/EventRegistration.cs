namespace KirmiziFil.Web.Entities;

public class EventRegistration : BaseEntity
{
    public int EventId { get; set; }

    public Event? Event { get; set; }

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    public string? Phone { get; set; }

    public string? Note { get; set; }

    public RegistrationStatus Status { get; set; }

    public DateTime ConsentGivenAt { get; set; }
}
