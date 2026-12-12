using KirmiziFil.Web.Localization;
using KirmiziFil.Business.Services;
using KirmiziFil.Business.Visitors;
using KirmiziFil.Dto;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Atölyeler (/atolyeler ve /atolyeler/{slug}).</summary>
public class WorkshopController : Controller
{
    private const string ResultKey = "WorkshopRegistrationResult";
    private const string FormFragment = "kayit";

    private readonly IWorkshopService _workshopService;
    private readonly ISiteContentService _siteContent;

    public WorkshopController(IWorkshopService workshopService, ISiteContentService siteContent)
    {
        _workshopService = workshopService;
        _siteContent = siteContent;
    }

    [HttpGet("atolyeler")]
    public async Task<IActionResult> Index()
    {
        var workshops = await _workshopService.GetOpenWorkshopsAsync();
        var texts = await _siteContent.GetTextsAsync();

        var vm = new WorkshopIndexViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = texts["workshop.hero.title"],
                Description = texts["workshop.hero.description"],
                Color = "yellow",
                PrimaryButtonText = SiteCulture.T("Atölyeleri Gör"),
                PrimaryButtonUrl = "#atolyeler"
            },

            Workshops = workshops
                .Select(WorkshopInfo.FromDto)
                .ToList()
        };

        return View(vm);
    }

    [HttpGet("atolyeler/{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var workshop = await _workshopService.GetBySlugAsync(slug);

        if (workshop is null)
        {
            return NotFound();
        }

        var vm = BuildDetail(workshop, new RegistrationFormModel());
        vm.RegistrationResult = TempData[ResultKey] as string;
        vm.ReminderToken = TempData[VisitorKeys.ReminderToken] as string;

        return View(vm);
    }

    [HttpPost("atolyeler/{slug}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(string slug, [Bind(Prefix = "Form")] RegistrationFormModel form, [FromServices] IVisitorTokenService tokens)
    {
        var workshop = await _workshopService.GetBySlugAsync(slug);

        if (workshop is null)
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
            var result = await _workshopService.RegisterAsync(slug, form.ToDto());

            switch (result)
            {
                case RegistrationResult.Confirmed:
                case RegistrationResult.Waitlisted:
                    TempData[ResultKey] = result.ToString();
                    TempData[VisitorKeys.ReminderToken] = tokens.CreateActivityToken(RegistrationTarget.Workshop, workshop.Id, form.Email);
                    return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);

                case RegistrationResult.AlreadyRegistered:
                    ModelState.AddModelError("Form.Email", SiteCulture.T("Bu e-posta adresiyle bu atölyeye zaten kayıt olunmuş."));
                    break;

                case RegistrationResult.Closed:
                    ModelState.AddModelError(string.Empty, SiteCulture.T("Bu atölyenin kaydı kapandı."));
                    break;
            }
        }

        var vm = BuildDetail(workshop, form);
        return View(vm);
    }

    private static WorkshopDetailViewModel BuildDetail(WorkshopDto workshop, RegistrationFormModel form)
    {
        return new WorkshopDetailViewModel
        {
            Workshop = WorkshopInfo.FromDto(workshop),
            Form = form,
            IsRegistrationOpen = workshop.IsRegistrationOpen
        };
    }
}
