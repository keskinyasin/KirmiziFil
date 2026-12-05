using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Admin paneli giriş/çıkış ve kişinin kendi şifresini değiştirmesi.</summary>
public interface IAccountService
{
    Task<LoginResult> SignInAsync(string email, string password, bool rememberMe);

    Task SignOutAsync();

    Task<OperationResultDto> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
}
