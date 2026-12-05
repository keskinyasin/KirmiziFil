using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;

namespace KirmiziFil.Business.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public AccountService(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<LoginResult> SignInAsync(string email, string password, bool rememberMe)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());

        if (user is null)
        {
            return LoginResult.InvalidCredentials;
        }

        // 5 hatalı denemede hesap 15 dakika kilitlenir (bkz. AddIdentity ayarları).
        var result = await _signInManager.PasswordSignInAsync(user, password, rememberMe, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return LoginResult.LockedOut;
        }

        if (!result.Succeeded)
        {
            return LoginResult.InvalidCredentials;
        }

        user.LastLoginAt = DateTime.Now;
        await _userManager.UpdateAsync(user);

        return LoginResult.Success;
    }

    public Task SignOutAsync()
    {
        return _signInManager.SignOutAsync();
    }

    public async Task<OperationResultDto> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return OperationResultDto.Fail("Kullanıcı bulunamadı.");
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            return OperationResultDto.Fail(result.Errors.Select(e => e.Description));
        }

        // Güvenlik damgası değişti; oturumu yeni şifreyle tazele.
        await _signInManager.RefreshSignInAsync(user);
        return OperationResultDto.Ok();
    }
}
