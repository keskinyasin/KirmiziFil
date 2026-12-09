using System.Text;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Program: atölye, kurs ve etkinliklerin aylık takvimi ve "Takvime ekle".</summary>
[Route("program")]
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
            BasePath = "/program",
            Weeks = CalendarMonthViewModel.BuildWeeks(year, month, entries)
        });
    }

    /// <summary>Telefon takvimi / Outlook için .ics (kurslarda tüm dersler).</summary>
    [HttpGet("takvim/{kind:regex(^(atolye|kurs|etkinlik)$)}/{slug}.ics")]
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
}
