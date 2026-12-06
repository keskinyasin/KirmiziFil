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
    private readonly IWorkshopAdminService _workshops;
    private readonly IEventAdminService _events;
    private readonly IActivityDecisionService _decisions;
    private readonly IReviewQueueService _reviews;

    public DashboardController(
        ISiteContentService siteContent,
        IAnalyticsService analytics,
        ISuggestionService suggestions,
        IBlogAdminService blog,
        IWorkshopAdminService workshops,
        IEventAdminService events,
        IActivityDecisionService decisions,
        IReviewQueueService reviews)
    {
        _siteContent = siteContent;
        _analytics = analytics;
        _suggestions = suggestions;
        _blog = blog;
        _workshops = workshops;
        _events = events;
        _decisions = decisions;
        _reviews = reviews;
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
            PendingPosts = await _blog.CountPendingReviewAsync(),
            PendingWorkshops = await _workshops.CountPendingReviewAsync(),
            PendingEvents = await _events.CountPendingReviewAsync(),
            PendingReviews = User.IsInRole(KirmiziFil.Entities.AppRoles.Admin) ? await _reviews.CountPendingAsync() : 0,
            Decisions = User.IsInRole(KirmiziFil.Entities.AppRoles.Admin)
                ? await _decisions.GetDueAsync()
                : Array.Empty<KirmiziFil.Dto.ActivityDecisionDto>()
        });
    }
}
