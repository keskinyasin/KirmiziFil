namespace KirmiziFil.Dto;

/// <summary>Onarım başvurusu için Web'den Business'a giden veri.</summary>
public class RepairRequestCreateDto
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string ItemCategory { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string ProblemDescription { get; set; } = "";
    public int? EventId { get; set; }
}
