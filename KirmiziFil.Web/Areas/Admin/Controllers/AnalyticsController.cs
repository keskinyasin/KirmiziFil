using KirmiziFil.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[Route("admin/istatistikler")]
public class AnalyticsController : AdminControllerBase
{
    public static readonly int[] PeriodOptions = { 7, 30, 90, 365 };

    private readonly IAnalyticsService _analytics;

    public AnalyticsController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int gun = 30)
    {
        var days = PeriodOptions.Contains(gun) ? gun : 30;
        return View(await _analytics.GetReportAsync(days));
    }
}
