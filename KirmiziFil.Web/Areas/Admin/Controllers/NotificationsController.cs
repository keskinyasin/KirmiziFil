using KirmiziFil.Business.Notifications;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Bildirim merkezi: zil listesi, okundu işaretleme, kişisel tercihler (hangi olay hangi kanaldan)
/// ve bu cihazda telefon/bilgisayar bildirimlerini açma.
/// </summary>
[Route("admin/bildirimler")]
public class NotificationsController : AdminControllerBase
{
    private readonly IPushNotificationService _push;
    private readonly INotificationCenter _center;

    public NotificationsController(IPushNotificationService push, INotificationCenter center)
    {
        _push = push;
        _center = center;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(new NotificationListViewModel { Items = await _center.GetLatestAsync(CurrentUserId) });
    }

    /// <summary>Bildirimi okundu say ve ilgili sayfayı aç.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Open(int id)
    {
        var url = await _center.OpenAsync(CurrentUserId, id);
        return url is null ? RedirectToAction(nameof(Index)) : LocalRedirect(url);
    }

    [HttpPost("okundu")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _center.MarkAllReadAsync(CurrentUserId);
        Flash("Tüm bildirimler okundu sayıldı.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("ayarlar")]
    public async Task<IActionResult> Settings()
    {
        return View(new NotificationsPageViewModel
        {
            PublicKey = _push.PublicKey,
            Devices = await _push.GetDevicesAsync(CurrentUserId),
            Preferences = await _center.GetPreferencesAsync(CurrentUserId)
        });
    }

    /// <summary>Her tür için işaretli kanallar: "p_ReviewSubmitted" = Panel, Push, Email.</summary>
    [HttpPost("ayarlar")]
    public async Task<IActionResult> SaveSettings()
    {
        var allowed = await _center.GetPreferencesAsync(CurrentUserId);
        var choices = new Dictionary<NotificationType, NotificationChannels>();

        foreach (var preference in allowed)
        {
            var channels = NotificationChannels.None;

            foreach (var value in Request.Form["p_" + preference.Type])
            {
                if (Enum.TryParse<NotificationChannels>(value, out var channel))
                {
                    channels |= channel;
                }
            }

            choices[preference.Type] = channels;
        }

        await _center.SavePreferencesAsync(CurrentUserId, choices);
        Flash("Bildirim tercihlerin kaydedildi.");
        return RedirectToAction(nameof(Settings));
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
        return RedirectToAction(nameof(Settings));
    }
}
