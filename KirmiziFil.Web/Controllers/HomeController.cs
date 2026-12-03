using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

public class HomeController : Controller
{
    private const int UpcomingEventCount = 4;

    private readonly IEventService _eventService;

    public HomeController(IEventService eventService)
    {
        _eventService = eventService;
    }

    public async Task<IActionResult> Index()
    {
        var upcomingEvents = await _eventService.GetUpcomingEventsAsync(UpcomingEventCount);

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
            }
        };

        return View(vm);
    }
}
