using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class RepairRequestAdminDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string ItemCategory { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string ProblemDescription { get; set; } = "";
    public RepairRequestStatus Status { get; set; }
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Başvuruda seçilen Repair Cafe buluşması.</summary>
    public int? EventId { get; set; }
    public string? EventTitle { get; set; }
    public DateTime? EventDate { get; set; }
}
