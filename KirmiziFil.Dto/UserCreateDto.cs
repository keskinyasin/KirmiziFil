namespace KirmiziFil.Dto;

public class UserCreateDto
{
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "";
    public KirmiziFil.Entities.EditorPermissions Permissions { get; set; } = KirmiziFil.Entities.EditorPermissionSets.Default;
}
