using System.Text;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Takvim: atölye, kurs ve etkinliklerin aylık takvimi ve "Takvime ekle". (Eski adres /program buraya yönlenir.)</summary>
[Route("takvim")]
public class ProgramController : Controller
{
    private readonly ICalendarService _calendar;

    public ProgramController(ICalendarService calendar)
    {
        _calendar = calendar;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? ay, string? gorunum, string? tur)
    {
        var (year, month) = CalendarMonthViewModel.ParseMonth(ay);
        var (from, to) = CalendarMonthViewModel.GridRange(year, month);
        var filter = CalendarKinds.FromSlug(tur);
        var entries = await _calendar.GetEntriesAsync(from, to, includeUnpublished: false);

        if (filter is CalendarKind k)
        {
            entries = entries.Where(e => e.Kind == k).ToList();
        }

        return View(new CalendarMonthViewModel
        {
            Year = year,
            Month = month,
            View = gorunum == "liste" ? "liste" : "ay",
            Filter = filter,
            BasePath = "/takvim",
            FeedUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/takvim/abone.ics",
            Weeks = CalendarMonthViewModel.BuildWeeks(year, month, entries)
        });
    }

    /// <summary>Telefon takvimi / Outlook için .ics (kurslarda tüm dersler).</summary>
    [HttpGet("ekle/{kind:regex(^(atolye|kurs|etkinlik)$)}/{slug}.ics")]
    public async Task<IActionResult> Ics(string kind, string slug)
    {
        var siteUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var ics = await _calendar.GetIcsAsync(kind, slug, siteUrl);

        if (ics is null)
        {
            return NotFound();
        }

        return File(Encoding.UTF8.GetBytes(ics.Value.Content), "text/calendar; charset=utf-8", ics.Value.FileName);
    }

    /// <summary>Takvim aboneliği: Google Takvim / Apple / Outlook bu adresi birkaç saatte bir yeniler.</summary>
    [HttpGet("abone.ics")]
    public async Task<IActionResult> Feed()
    {
        var siteUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var ics = await _calendar.GetFeedAsync(siteUrl);
        return File(Encoding.UTF8.GetBytes(ics), "text/calendar; charset=utf-8");
    }

    /// <summary>Panel kullanıcısına özel abonelik (taslaklar dahil). Bağlantıdaki anahtar şifre gibidir.</summary>
    [HttpGet("ekip/{token:length(40)}.ics")]
    public async Task<IActionResult> TeamFeed(string token)
    {
        var siteUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var ics = await _calendar.GetTeamFeedAsync(token, siteUrl);

        if (ics is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Robots-Tag"] = "noindex";
        return File(Encoding.UTF8.GetBytes(ics), "text/calendar; charset=utf-8");
    }

    // ---- Eski adresler (paylaşılmış bağlantılar boşa çıkmasın) ----

    [HttpGet("~/program")]
    public IActionResult OldIndex() => RedirectPermanent("/takvim" + Request.QueryString);

    [HttpGet("~/program/takvim/{kind:regex(^(atolye|kurs|etkinlik)$)}/{slug}.ics")]
    public IActionResult OldIcs(string kind, string slug) => RedirectPermanent($"/takvim/ekle/{kind}/{Uri.EscapeDataString(slug)}.ics");
}
