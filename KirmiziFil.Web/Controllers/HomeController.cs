using KirmiziFil.Business.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

public class HomeController : Controller
{
    private const int UpcomingEventCount = 4;
    private const int UpcomingWorkshopCount = 4;
    private const int UpcomingCourseCount = 4;
    private const int LatestPostCount = 3;

    private readonly IEventService _eventService;
    private readonly IWorkshopService _workshopService;
    private readonly IBlogService _blogService;
    private readonly ISiteContentService _siteContent;

    public HomeController(
        IEventService eventService,
        IWorkshopService workshopService,
        IBlogService blogService,
        ISiteContentService siteContent)
    {
        _eventService = eventService;
        _workshopService = workshopService;
        _blogService = blogService;
        _siteContent = siteContent;
    }

    public async Task<IActionResult> Index()
    {
        var upcomingEvents = await _eventService.GetUpcomingEventsAsync(UpcomingEventCount);
        var upcomingWorkshops = await _workshopService.GetOpenWorkshopsAsync();
        var upcomingCourses = await _workshopService.GetOpenWorkshopsAsync(KirmiziFil.Entities.WorkshopKind.Course);
        var latestPosts = await _blogService.GetLatestPostsAsync(LatestPostCount);
        var texts = await _siteContent.GetTextsAsync();

        var vm = new HomeViewModel
        {
            Hero = new HeroViewModel
            {
                TitleLine1 = texts["home.hero.line1"],
                TitleLine2 = texts["home.hero.line2"],
                TitleHighlight = texts["home.hero.highlight"],
                Description = texts["home.hero.description"],
                PrimaryButtonText = texts["home.hero.primaryButton"],
                PrimaryButtonUrl = "/manifesto",
                SecondaryButtonText = texts["home.hero.secondaryButton"],
                SecondaryButtonUrl = "/topluluk",
                Image = "/images/hero/elephant.png"
            },

            Events = new EventsViewModel
            {
                Title = texts["home.events.title"],
                EmptyMessage = texts["home.events.empty"],
                AllEventsUrl = "/etkinlikler",

                Events = upcomingEvents.Select(EventItem.FromDto).ToList()
            },

            Workshops = new EventsViewModel
            {
                Title = texts["home.workshops.title"],
                EmptyMessage = texts["home.workshops.empty"],
                AllEventsUrl = "/atolyeler",

                Events = upcomingWorkshops
                    .Take(UpcomingWorkshopCount)
                    .Select(EventItem.FromWorkshop)
                    .ToList()
            },

            Courses = new EventsViewModel
            {
                Title = texts["home.courses.title"],
                EmptyMessage = texts["home.courses.empty"],
                AllEventsUrl = "/kurslar",

                Events = upcomingCourses
                    .Take(UpcomingCourseCount)
                    .Select(EventItem.FromWorkshop)
                    .ToList()
            },

            LatestPosts = new LatestPostsViewModel
            {
                AllPostsUrl = "/blog",

                Posts = latestPosts.Select(BlogPostItem.FromDto).ToList()
            },

            CommunityCta = new CommunityCtaViewModel
            {
                Title = texts["home.community.title"],
                Description = texts["home.community.description"],
                PrimaryButtonText = texts["home.community.primaryButton"],
                PrimaryButtonUrl = "/topluluk/gonullu-ol",
                SecondaryButtonText = texts["home.community.secondaryButton"],
                SecondaryButtonUrl = "/topluluk/uyelik"
            }
        };

        return View(vm);
    }
}
