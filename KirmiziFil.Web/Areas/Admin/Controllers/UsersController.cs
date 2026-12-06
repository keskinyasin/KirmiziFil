using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Panel kullanıcıları: yalnızca Yönetici rolü görebilir.</summary>
[Route("admin/kullanicilar")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersController : AdminControllerBase
{
    private readonly IUserAdminService _userAdmin;

    public UsersController(IUserAdminService userAdmin)
    {
        _userAdmin = userAdmin;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(await BuildPageAsync(new UserCreateFormModel()));
    }

    [HttpPost("ekle")]
    public async Task<IActionResult> Create([Bind(Prefix = "NewUser")] UserCreateFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _userAdmin.CreateAsync(form.ToDto());

            if (result.Succeeded)
            {
                Flash($"{form.DisplayName} eklendi. Giriş bilgilerini kendisine güvenli bir yoldan ilet.");
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }
        }

        form.Password = "";
        return View(nameof(Index), await BuildPageAsync(form));
    }

    [HttpPost("{id:int}/rol")]
    public async Task<IActionResult> ChangeRole(int id, string role)
    {
        var result = await _userAdmin.ChangeRoleAsync(id, role, CurrentUserId);
        Flash(result.Succeeded ? "Rol güncellendi." : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/izinler")]
    public async Task<IActionResult> SetPermissions(int id, List<EditorPermissions>? permissions)
    {
        var result = await _userAdmin.SetPermissionsAsync(id, EditorPermissionCatalog.Combine(permissions));
        Flash(result.Succeeded
                ? "İzinler güncellendi. Kişi açık bir oturumdaysa en geç bir dakika içinde geçerli olur."
                : string.Join(" ", result.Errors),
            !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/durum")]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        var result = await _userAdmin.SetActiveAsync(id, active, CurrentUserId);
        Flash(result.Succeeded
                ? (active ? "Hesap yeniden açıldı." : "Hesap devre dışı bırakıldı.")
                : string.Join(" ", result.Errors),
            !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    private async Task<UsersPageViewModel> BuildPageAsync(UserCreateFormModel form)
    {
        return new UsersPageViewModel
        {
            Users = await _userAdmin.GetUsersAsync(),
            CurrentUserId = CurrentUserId,
            NewUser = form
        };
    }
}
