using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class UserAdminService : IUserAdminService
{
    private readonly UserManager<AppUser> _userManager;

    public UserAdminService(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<UserDto>> GetUsersAsync()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.DisplayName)
            .ToListAsync();

        var list = new List<UserDto>(users.Count);

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            list.Add(new UserDto
            {
                Id = user.Id,
                DisplayName = user.DisplayName,
                Email = user.Email ?? "",
                Role = roles.Contains(AppRoles.Admin) ? AppRoles.Admin : roles.FirstOrDefault() ?? "",
                IsActive = !IsDeactivated(user),
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                Permissions = user.Permissions
            });
        }

        return list;
    }

    public async Task<OperationResultDto> CreateAsync(UserCreateDto dto)
    {
        if (!AppRoles.All.Contains(dto.Role))
        {
            return OperationResultDto.Fail("Geçersiz rol.");
        }

        var email = dto.Email.Trim();

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = dto.DisplayName.Trim(),
            CreatedAt = DateTime.Now,
            Permissions = dto.Permissions & EditorPermissionSets.All
        };

        var result = await _userManager.CreateAsync(user, dto.Password);

        if (!result.Succeeded)
        {
            return OperationResultDto.Fail(result.Errors.Select(e => e.Description));
        }

        await _userManager.AddToRoleAsync(user, dto.Role);
        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> ChangeRoleAsync(int userId, string role, int actingUserId)
    {
        if (!AppRoles.All.Contains(role))
        {
            return OperationResultDto.Fail("Geçersiz rol.");
        }

        if (userId == actingUserId)
        {
            return OperationResultDto.Fail("Kendi rolünü değiştiremezsin.");
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return OperationResultDto.Fail("Kullanıcı bulunamadı.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Contains(AppRoles.Admin) && role != AppRoles.Admin && await IsLastActiveAdminAsync(user))
        {
            return OperationResultDto.Fail("Son aktif yöneticinin rolü değiştirilemez.");
        }

        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, role);

        // Rol çerezde tutulur; güvenlik damgası yenilenince eski oturum geçersizleşir.
        await _userManager.UpdateSecurityStampAsync(user);
        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> SetPermissionsAsync(int userId, EditorPermissions permissions)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return OperationResultDto.Fail("Kullanıcı bulunamadı.");
        }

        user.Permissions = permissions & EditorPermissionSets.All;
        var result = await _userManager.UpdateAsync(user);

        return result.Succeeded
            ? OperationResultDto.Ok()
            : OperationResultDto.Fail(result.Errors.Select(e => e.Description));
    }

    public async Task<OperationResultDto> SetActiveAsync(int userId, bool active, int actingUserId)
    {
        if (userId == actingUserId)
        {
            return OperationResultDto.Fail("Kendi hesabını devre dışı bırakamazsın.");
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return OperationResultDto.Fail("Kullanıcı bulunamadı.");
        }

        if (!active && await _userManager.IsInRoleAsync(user, AppRoles.Admin) && await IsLastActiveAdminAsync(user))
        {
            return OperationResultDto.Fail("Son aktif yönetici devre dışı bırakılamaz.");
        }

        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(user, active ? null : DateTimeOffset.MaxValue);

        if (active)
        {
            await _userManager.ResetAccessFailedCountAsync(user);
        }

        await _userManager.UpdateSecurityStampAsync(user);
        return OperationResultDto.Ok();
    }

    private static bool IsDeactivated(AppUser user)
    {
        return user.LockoutEnd.HasValue && user.LockoutEnd.Value.Year >= 9999;
    }

    private async Task<bool> IsLastActiveAdminAsync(AppUser user)
    {
        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        return admins.Count(a => !IsDeactivated(a) && a.Id != user.Id) == 0;
    }
}
