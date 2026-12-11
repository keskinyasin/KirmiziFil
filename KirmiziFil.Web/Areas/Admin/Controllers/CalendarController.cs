using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Panel takvimi: taslaklar dahil tüm atölye, kurs ve etkinlikler; doluluk, karar uyarısı, iptaller.
/// Bir güne tıklayınca o tarihle yeni içerik eklenir. Her editör yalnızca izinli türleri görür.
/// </summary>
[RequirePermission(EditorPermissions.Workshops | EditorPermissions.Courses | EditorPermissions.Events)]
[Route("admin/takvim")]
public class CalendarController : AdminControllerBase
{
    private readonly ICalendarService _calendar;

    public CalendarController(ICalendarService calendar)
    {
        _calendar = calendar;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? ay, string? gorunum, string? tur)
    {
        var (year, month) = CalendarMonthViewModel.ParseMonth(ay);
        var (from, to) = CalendarMonthViewModel.GridRange(year, month);

        var kinds = new List<CalendarKind>();
        var newLinks = new List<(string, string)>();

        if (User.Can(EditorPermissions.Workshops))
        {
            kinds.Add(CalendarKind.Workshop);
            newLinks.Add(("Atölye", "/admin/atolyeler/yeni"));
        }

        if (User.Can(EditorPermissions.Courses))
        {
            kinds.Add(CalendarKind.Course);
            newLinks.Add(("Kurs", "/admin/kurslar/yeni"));
        }

        if (User.Can(EditorPermissions.Events))
        {
            kinds.Add(CalendarKind.Event);
            kinds.Add(CalendarKind.Repair);
            newLinks.Add(("Etkinlik", "/admin/etkinlikler/yeni"));
        }

        var filter = CalendarKinds.FromSlug(tur);
        var entries = (await _calendar.GetEntriesAsync(from, to, includeUnpublished: true))
            .Where(e => kinds.Contains(e.Kind))
            .Where(e => filter is null || e.Kind == filter)
            .ToList();

        var token = await _calendar.FindFeedTokenAsync(CurrentUserId);

        return View(new CalendarMonthViewModel
        {
            FeedUrl = token is null ? null : $"{Request.Scheme}://{Request.Host}{Request.PathBase}/takvim/ekip/{token}.ics",
            Year = year,
            Month = month,
            View = gorunum == "liste" ? "liste" : "ay",
            Filter = filter,
            Kinds = kinds,
            IsAdmin = true,
            BasePath = "/admin/takvim",
            NewLinks = newLinks,
            Weeks = CalendarMonthViewModel.BuildWeeks(year, month, entries)
        });
    }

    /// <summary>Kişiye özel abonelik bağlantısı oluşturur; reset ile yenisini verir (eskisi çalışmaz olur).</summary>
    [HttpPost("baglanti")]
    public async Task<IActionResult> FeedLink(bool reset = false)
    {
        await _calendar.GetFeedTokenAsync(CurrentUserId, reset);
        Flash(reset
            ? "Yeni bağlantı oluşturuldu. Eski bağlantıyla eklenen takvim artık güncellenmez; yenisini ekle."
            : "Takvim bağlantın hazır.");
        return Redirect("/admin/takvim#abonelik");
    }
}
