using KirmiziFil.Web.Localization;
using System.Globalization;
using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KirmiziFil.Web.Controllers;

/// <summary>Tamir sayfası (/tamir): yaklaşan tamir buluşmaları ve başvuru formu.</summary>
[Route("tamir")]
public class RepairController : Controller
{
    private const int StoryCount = 3;
    private const int UpcomingEventCount = 4;
    private const string SuccessKey = "RepairRequestSucceeded";
    private const string FormFragment = "kayit";

    private static CultureInfo Turkish => SiteCulture.Dates;

    private readonly IEventService _eventService;
    private readonly IBlogService _blogService;
    private readonly IRepairService _repairService;
    private readonly ISiteContentService _siteContent;

    public RepairController(
        IEventService eventService,
        IBlogService blogService,
        IRepairService repairService,
        ISiteContentService siteContent)
    {
        _eventService = eventService;
        _blogService = blogService;
        _repairService = repairService;
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = await BuildViewModelAsync(new RepairRequestFormModel());

        vm.SubmitSucceeded = TempData[SuccessKey] is true;

        return View(vm);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] RepairRequestFormModel form)
    {
        // Gizli alan doluysa gönderen büyük olasılıkla bir bot: kaydetmeden başarılı gibi davran.
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[SuccessKey] = true;
            return RedirectToAction(nameof(Index), null, null, FormFragment);
        }

        if (!string.IsNullOrEmpty(form.ItemCategory) &&
            !_repairService.ItemCategories.Contains(form.ItemCategory))
        {
            ModelState.AddModelError("Form.ItemCategory", SiteCulture.T("Lütfen listeden bir eşya türü seç."));
        }

        if (!ModelState.IsValid)
        {
            var vm = await BuildViewModelAsync(form);
            return View(vm);
        }

        await _repairService.CreateRequestAsync(form.ToDto());

        // Post/Redirect/Get: sayfa yenilenince form tekrar gönderilmesin
        TempData[SuccessKey] = true;
        return RedirectToAction(nameof(Index), null, null, FormFragment);
    }

    private async Task<RepairPageViewModel> BuildViewModelAsync(RepairRequestFormModel form)
    {
        var events = await _eventService.GetUpcomingEventsAsync(UpcomingEventCount, EventCategories.Repair);
        var stories = await _blogService.GetLatestPostsAsync(StoryCount, EventCategories.Repair);
        var texts = await _siteContent.GetTextsAsync();

        return new RepairPageViewModel
        {
            Hero = new PageHeroViewModel
            {
                Eyebrow = texts["repair.hero.eyebrow"],
                Title = texts["repair.hero.title"],
                Description = texts["repair.hero.description"],
                Color = "red",
                PrimaryButtonText = SiteCulture.T("Kayıt Ol"),
                PrimaryButtonUrl = "#" + FormFragment,
                SecondaryButtonText = SiteCulture.T("Nasıl Çalışır?"),
                SecondaryButtonUrl = "#nasil-calisir"
            },

            Stories = stories.Select(BlogPostItem.FromDto).ToList(),

            Events = new EventsViewModel
            {
                Title = SiteCulture.T("Yaklaşan Tamir Buluşmaları"),
                EmptyMessage = SiteCulture.T("Şu an planlanmış bir tamir buluşması yok. Formu doldurursan yeni etkinlikte sana haber veririz."),
                AllEventsUrl = "/etkinlikler",
                Events = events.Select(EventItem.FromDto).ToList()
            },

            Form = form,

            CategoryOptions = _repairService.ItemCategories
                .Select(c => new SelectListItem(SiteCulture.T(c), c))
                .ToList(),

            EventOptions = events
                .Select(e => new SelectListItem(
                    $"{e.Title} – {e.StartDate.ToString("d MMMM dddd, HH:mm", Turkish)}",
                    e.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList()
        };
    }
}
