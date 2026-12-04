using System.Globalization;
using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

[Route("etkinlikler")]
public class EventsController : Controller
{
    private const int MaxListedEvents = 100;
    private const string ResultKey = "EventRegistrationResult";
    private const string FormFragment = "kayit";

    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var events = await _eventService.GetUpcomingEventsAsync(MaxListedEvents);
        var counts = await _eventService.GetConfirmedCountsAsync(events.Select(e => e.Id));

        var vm = new EventIndexViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = "Birlikte buluşuyoruz.",
                Description =
                    "Film gösterimlerinden vegan brunch'lara, söyleşilerden takas günlerine; bir araya geliyor, paylaşıyor, tartışıyor ve birlikte vakit geçiriyoruz.",
                Color = "green",
                PrimaryButtonText = "Etkinlikleri Gör",
                PrimaryButtonUrl = "#etkinlikler"
            },

            Months = events
                .GroupBy(e => new { e.StartDate.Year, e.StartDate.Month })
                .Select(g => new EventMonthGroup
                {
                    Title = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy", Turkish),
                    Events = g.Select(e => EventInfo.FromEntity(e, counts.GetValueOrDefault(e.Id))).ToList()
                })
                .ToList()
        };

        return View(vm);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var ev = await _eventService.GetBySlugAsync(slug);

        if (ev is null)
        {
            return NotFound();
        }

        var vm = await BuildDetailAsync(ev, new RegistrationFormModel());
        vm.RegistrationResult = TempData[ResultKey] as string;

        return View(vm);
    }

    [HttpPost("{slug}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(string slug, [Bind(Prefix = "Form")] RegistrationFormModel form)
    {
        var ev = await _eventService.GetBySlugAsync(slug);

        if (ev is null)
        {
            return NotFound();
        }

        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran.
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[ResultKey] = nameof(RegistrationResult.Confirmed);
            return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);
        }

        if (ModelState.IsValid)
        {
            var result = await _eventService.RegisterAsync(ev, form);

            switch (result)
            {
                case RegistrationResult.Confirmed:
                case RegistrationResult.Waitlisted:
                    TempData[ResultKey] = result.ToString();
                    return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);

                case RegistrationResult.AlreadyRegistered:
                    ModelState.AddModelError("Form.Email", "Bu e-posta adresiyle bu etkinliğe zaten kayıt olunmuş.");
                    break;

                case RegistrationResult.Closed:
                    ModelState.AddModelError(string.Empty, "Bu etkinlik için kayıt kapandı.");
                    break;
            }
        }

        var vm = await BuildDetailAsync(ev, form);
        return View(vm);
    }

    private async Task<EventDetailViewModel> BuildDetailAsync(Event ev, RegistrationFormModel form)
    {
        var counts = await _eventService.GetConfirmedCountsAsync([ev.Id]);

        return new EventDetailViewModel
        {
            Event = EventInfo.FromEntity(ev, counts.GetValueOrDefault(ev.Id)),
            Form = form,
            IsRegistrationOpen = _eventService.IsRegistrationOpen(ev)
        };
    }
}
