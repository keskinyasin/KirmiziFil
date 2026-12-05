using System.Security.Claims;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Tüm admin controller'larının tabanı: giriş zorunlu (Yönetici veya Editör),
/// POST isteklerinde CSRF koruması otomatik.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.PanelUsers)]
[AutoValidateAntiforgeryToken]
public abstract class AdminControllerBase : Controller
{
    public const string FlashKey = "AdminFlash";
    public const string FlashErrorKey = "AdminFlashError";

    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Yönlendirmeden sonra sayfanın üstünde gösterilecek mesaj.</summary>
    protected void Flash(string message, bool isError = false)
    {
        TempData[FlashKey] = message;
        TempData[FlashErrorKey] = isError;
    }
}
