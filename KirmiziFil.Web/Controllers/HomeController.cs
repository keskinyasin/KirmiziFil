using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

public class HomeController : Controller
{
    private const int UpcomingEventCount = 4;
    private const int LatestPostCount = 3;

    private readonly IEventService _eventService;
    private readonly IBlogService _blogService;

    public HomeController(IEventService eventService, IBlogService blogService)
    {
        _eventService = eventService;
        _blogService = blogService;
    }

    public async Task<IActionResult> Index()
    {
        var upcomingEvents = await _eventService.GetUpcomingEventsAsync(UpcomingEventCount);
        var latestPosts = await _blogService.GetLatestPostsAsync(LatestPostCount);

        var vm = new HomeViewModel
        {
            Hero = new HeroViewModel
            {

                TitleLine1 = "ONAR.",

                TitleLine2 = "DÖNÜŞTÜR.",

                TitleHighlight = "PAYLAŞ.",

                Description =
                    "Eşyana, doğaya ve insanlara iyi bak. Birlikte onaralım, dönüştürelim ve paylaşalım. Daha güzel bir dünya mümkün.",

                PrimaryButtonText = "Manifestoyu Oku",

                PrimaryButtonUrl = "/manifesto",

                SecondaryButtonText = "Topluluğa Katıl",

                SecondaryButtonUrl = "/community",

                Image = "/images/hero/elephant.png"
            },

            Events = new EventsViewModel
            {
                AllEventsUrl = "/etkinlikler",

                Events = upcomingEvents.Select(EventItem.FromEntity).ToList()
            },

            LatestPosts = new LatestPostsViewModel
            {
                AllPostsUrl = "/blog",

                Posts = latestPosts.Select(BlogPostItem.FromEntity).ToList()
            },

            CommunityCta = new CommunityCtaViewModel
            {
                Title = "Topluluğa Katıl",

                Description =
                    "Onarım atölyelerinde gönüllü ol, bilgini paylaş ya da sadece bir kahve için uğra. Kırmızı Fil, birlikte büyüyen bir topluluk.",

                PrimaryButtonText = "Gönüllü Ol",

                PrimaryButtonUrl = "/topluluk/gonullu-ol",

                SecondaryButtonText = "Üye Ol",

                SecondaryButtonUrl = "/topluluk/uyelik"
            }
        };

        return View(vm);
    }
}
