using KirmiziFil.Business.Services;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[Route("admin")]
public class DashboardController : AdminControllerBase
{
    private readonly ISiteContentService _siteContent;
    private readonly IAnalyticsService _analytics;
    private readonly ISuggestionService _suggestions;
    private readonly IBlogAdminService _blog;

    public DashboardController(
        ISiteContentService siteContent,
        IAnalyticsService analytics,
        ISuggestionService suggestions,
        IBlogAdminService blog)
    {
        _siteContent = siteContent;
        _analytics = analytics;
        _suggestions = suggestions;
        _blog = blog;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var items = await _siteContent.GetItemsAsync();
        var week = await _analytics.GetReportAsync(7);
        var suggestionCounts = await _suggestions.CountByStatusAsync();

        return View(new DashboardViewModel
        {
            TextCount = items.Count,
            CustomizedTextCount = items.Count(i => i.IsCustomized),
            VisitorsToday = week.Daily.LastOrDefault()?.Visitors ?? 0,
            VisitorsWeek = week.Visitors,
            BlogReadsWeek = week.BlogReads,
            NewSuggestions = suggestionCounts.GetValueOrDefault(KirmiziFil.Entities.SuggestionStatus.New),
            PendingPosts = await _blog.CountPendingReviewAsync()
        });
    }
}
