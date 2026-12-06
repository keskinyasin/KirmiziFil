namespace KirmiziFil.Dto;

/// <summary>Admin paneli kullanıcı listesindeki bir satır.</summary>
public class UserDto
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";

    /// <summary>"Admin" veya "Editor"</summary>
    public string Role { get; set; } = "";

    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Editör izinleri (yöneticide dikkate alınmaz).</summary>
    public KirmiziFil.Entities.EditorPermissions Permissions { get; set; }
}
