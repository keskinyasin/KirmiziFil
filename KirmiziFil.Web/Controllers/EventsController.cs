using KirmiziFil.Web.Localization;
using System.Globalization;
using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.Helpers;
using KirmiziFil.Business.Visitors;
using KirmiziFil.Dto;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

[Route("etkinlikler")]
public class EventsController : Controller
{
    private const int MaxListedEvents = 100;
    private const string ResultKey = "EventRegistrationResult";
    private const string FormFragment = "kayit";

    private static CultureInfo Turkish => SiteCulture.Dates;

    private readonly IEventService _eventService;
    private readonly ISiteContentService _siteContent;

    public EventsController(IEventService eventService, ISiteContentService siteContent)
    {
        _eventService = eventService;
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var events = await _eventService.GetUpcomingEventsAsync(MaxListedEvents);
        var texts = await _siteContent.GetTextsAsync();

        var vm = new EventIndexViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = texts["events.hero.title"],
                Description = texts["events.hero.description"],
                Color = "green",
                PrimaryButtonText = SiteCulture.T("Etkinlikleri Gör"),
                PrimaryButtonUrl = "#etkinlikler"
            },

            Months = events
                .GroupBy(e => new { e.StartDate.Year, e.StartDate.Month })
                .Select(g => new EventMonthGroup
                {
                    Title = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy", Turkish),
                    Events = g.Select(EventInfo.FromDto).ToList()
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

        var vm = BuildDetail(ev, new RegistrationFormModel());
        vm.RegistrationResult = TempData[ResultKey] as string;
        vm.ReminderToken = TempData[VisitorKeys.ReminderToken] as string;
        vm.Payment = PaymentNotice.Read(TempData);

        return View(vm);
    }

    [HttpPost("{slug}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(string slug, [Bind(Prefix = "Form")] RegistrationFormModel form, [FromServices] IVisitorTokenService tokens,
        [FromServices] IPaymentService payments)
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

        // Rezervasyon ücreti varsa "iade edilmez" kutusu zorunlu
        if (ev.DepositAmount > 0 && ev.Participation == ParticipationType.Registration && !form.DepositTermsAccepted)
        {
            ModelState.AddModelError("Form.DepositTermsAccepted", SiteCulture.T("Devam etmek için rezervasyon ücretinin iade edilmediğini kabul ettiğini işaretlemelisin."));
        }

        if (ModelState.IsValid)
        {
            var result = await _eventService.RegisterAsync(slug, form.ToDto());

            switch (result)
            {
                case RegistrationResult.Confirmed:
                case RegistrationResult.Waitlisted:
                    TempData[ResultKey] = result.ToString();
                    TempData[VisitorKeys.ReminderToken] = tokens.CreateActivityToken(RegistrationTarget.Event, ev.Id, form.Email);
                    await PaymentNotice.StoreAsync(TempData, payments, RegistrationTarget.Event, ev.Id, form.Email);
                    return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);

                case RegistrationResult.AlreadyRegistered:
                    ModelState.AddModelError("Form.Email", SiteCulture.T("Bu e-posta adresiyle bu etkinliğe zaten kayıt olunmuş."));
                    break;

                case RegistrationResult.Closed:
                    ModelState.AddModelError(string.Empty, SiteCulture.T("Bu etkinlik için kayıt kapandı."));
                    break;
            }
        }

        var vm = BuildDetail(ev, form);
        return View(vm);
    }

    private static EventDetailViewModel BuildDetail(EventDto ev, RegistrationFormModel form)
    {
        return new EventDetailViewModel
        {
            Event = EventInfo.FromDto(ev),
            Form = form,
            IsRegistrationOpen = ev.IsRegistrationOpen
        };
    }
}
