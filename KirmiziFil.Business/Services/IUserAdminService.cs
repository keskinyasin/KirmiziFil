using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Panel kullanıcılarının yönetimi (yalnızca Yönetici rolü).</summary>
public interface IUserAdminService
{
    Task<IReadOnlyList<UserDto>> GetUsersAsync();

    Task<OperationResultDto> CreateAsync(UserCreateDto dto);

    Task<OperationResultDto> ChangeRoleAsync(int userId, string role, int actingUserId);

    /// <summary>Editörün izinlerini değiştirir; açık oturumuna en geç 1 dakikada yansır.</summary>
    Task<OperationResultDto> SetPermissionsAsync(int userId, EditorPermissions permissions);

    /// <summary>Hesabı devre dışı bırakır ya da yeniden açar. Kayıt silinmez.</summary>
    Task<OperationResultDto> SetActiveAsync(int userId, bool active, int actingUserId);
}
