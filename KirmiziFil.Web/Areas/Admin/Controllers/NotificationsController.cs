using KirmiziFil.Business.Notifications;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Bildirimler: bu cihazda bildirimleri açma/kapatma, test bildirimi ve kayıtlı cihazlar.
/// Yöneticiler onaya gönderilenler için, editörler kendi içeriklerinin onayı/düzeltmesi için bildirim alır.
/// </summary>
[Route("admin/bildirimler")]
public class NotificationsController : AdminControllerBase
{
    private readonly IPushNotificationService _push;

    public NotificationsController(IPushNotificationService push)
    {
        _push = push;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(new NotificationsPageViewModel
        {
            PublicKey = _push.PublicKey,
            Devices = await _push.GetDevicesAsync(CurrentUserId)
        });
    }

    /// <summary>Tarayıcının aboneliğini kaydeder (JSON).</summary>
    [HttpPost("abone")]
    public async Task<IActionResult> Subscribe([FromBody] PushSubscribeDto dto)
    {
        var result = await _push.SubscribeAsync(CurrentUserId, dto);
        return Json(new { ok = result.Succeeded, error = result.Errors.FirstOrDefault() });
    }

    [HttpPost("iptal")]
    public async Task<IActionResult> Unsubscribe([FromBody] PushSubscribeDto dto)
    {
        await _push.UnsubscribeAsync(CurrentUserId, dto.Endpoint);
        return Json(new { ok = true });
    }

    [HttpPost("test")]
    public async Task<IActionResult> Test()
    {
        var sent = await _push.SendToUserAsync(CurrentUserId, new PushPayloadDto(
            "Kırmızı Fil 🐘",
            "Bildirimler çalışıyor. Onay bekleyen bir şey olunca buraya gelecek.",
            "/admin/bildirimler",
            "test"));

        return Json(new { ok = sent > 0, sent });
    }

    [HttpPost("cihaz/{id:int}/sil")]
    public async Task<IActionResult> RemoveDevice(int id)
    {
        var result = await _push.RemoveDeviceAsync(CurrentUserId, id);
        Flash(result.Succeeded ? "Cihaz kaldırıldı; artık ona bildirim gitmeyecek." : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }
}
