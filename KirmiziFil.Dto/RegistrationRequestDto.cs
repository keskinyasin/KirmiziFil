namespace KirmiziFil.Dto;

/// <summary>Atölye ve etkinlik kaydı için Web'den Business'a giden veri.</summary>
public class RegistrationRequestDto
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Note { get; set; }
}
