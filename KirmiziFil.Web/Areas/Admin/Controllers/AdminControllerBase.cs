using System.Security.Claims;
using KirmiziFil.Dto;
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

    /// <summary>Onay akışı için işlemi yapan kullanıcı.</summary>
    protected ContentActorDto ContentActor => new() { UserId = CurrentUserId, IsAdmin = User.IsInRole(AppRoles.Admin) };

    protected void AddModelErrors(IEnumerable<string> errors)
    {
        foreach (var error in errors)
        {
            ModelState.AddModelError("", error);
        }
    }

    /// <summary>Onay akışı düğmesine göre kullanıcıya gösterilecek mesaj.</summary>
    protected static string ReviewMessage(ContentSaveAction action, string noun) => action switch
    {
        ContentSaveAction.SubmitForReview => $"{noun} onaya gönderildi. Yönetici onaylayınca yayına girecek.",
        ContentSaveAction.Publish => $"{noun} yayında.",
        ContentSaveAction.RequestChanges => "Düzeltme isteği editöre iletildi.",
        _ => "Taslak kaydedildi."
    };

    /// <summary>Yönlendirmeden sonra sayfanın üstünde gösterilecek mesaj.</summary>
    protected void Flash(string message, bool isError = false)
    {
        TempData[FlashKey] = message;
        TempData[FlashErrorKey] = isError;
    }
}
