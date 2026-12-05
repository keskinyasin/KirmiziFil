using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Panel kullanıcılarının yönetimi (yalnızca Yönetici rolü).</summary>
public interface IUserAdminService
{
    Task<IReadOnlyList<UserDto>> GetUsersAsync();

    Task<OperationResultDto> CreateAsync(UserCreateDto dto);

    Task<OperationResultDto> ChangeRoleAsync(int userId, string role, int actingUserId);

    /// <summary>Hesabı devre dışı bırakır ya da yeniden açar. Kayıt silinmez.</summary>
    Task<OperationResultDto> SetActiveAsync(int userId, bool active, int actingUserId);
}
