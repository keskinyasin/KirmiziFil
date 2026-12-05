using KirmiziFil.Business.Services;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[Route("admin")]
public class DashboardController : AdminControllerBase
{
    private readonly ISiteContentService _siteContent;
    private readonly IAnalyticsService _analytics;

    public DashboardController(ISiteContentService siteContent, IAnalyticsService analytics)
    {
        _siteContent = siteContent;
        _analytics = analytics;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var items = await _siteContent.GetItemsAsync();
        var week = await _analytics.GetReportAsync(7);

        return View(new DashboardViewModel
        {
            TextCount = items.Count,
            CustomizedTextCount = items.Count(i => i.IsCustomized),
            VisitorsToday = week.Daily.LastOrDefault()?.Visitors ?? 0,
            VisitorsWeek = week.Visitors,
            BlogReadsWeek = week.BlogReads
        });
    }
}
