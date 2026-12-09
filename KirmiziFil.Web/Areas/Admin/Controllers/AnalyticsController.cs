using KirmiziFil.Entities;
using KirmiziFil.Business.Services;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[RequirePermission(EditorPermissions.Analytics)]
[Route("admin/istatistikler")]
public class AnalyticsController : AdminControllerBase
{
    public static readonly int[] PeriodOptions = { 7, 30, 90, 365 };

    private readonly IAnalyticsService _analytics;
    private readonly IStatsService _stats;

    public AnalyticsController(IAnalyticsService analytics, IStatsService stats)
    {
        _analytics = analytics;
        _stats = stats;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int gun = 30, string? bolum = null)
    {
        var days = PeriodOptions.Contains(gun) ? gun : 30;
        var section = AnalyticsPageViewModel.Sections.Any(s => s.Key == bolum) ? bolum! : "genel";

        return View(new AnalyticsPageViewModel
        {
            Traffic = await _analytics.GetReportAsync(days),
            Stats = await _stats.GetAsync(days),
            Section = section
        });
    }
}
