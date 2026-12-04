using KirmiziFil.Web.Entities;
using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

public class WorkshopController : Controller
{
    private const string ResultKey = "WorkshopRegistrationResult";
    private const string FormFragment = "kayit";

    private readonly IWorkshopService _workshopService;

    public WorkshopController(IWorkshopService workshopService)
    {
        _workshopService = workshopService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var workshops = await _workshopService.GetOpenWorkshopsAsync();
        var counts = await _workshopService.GetConfirmedCountsAsync(workshops.Select(w => w.Id));

        var vm = new WorkshopIndexViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = "Öğren, üret, paylaş.",
                Description =
                    "Seramikten kitap kulübüne, dikişten film gecelerine; mekânımızda birlikte üretiyor ve öğreniyoruz. Sana uygun atölyeyi seç, yerini ayırt.",
                Color = "yellow",
                PrimaryButtonText = "Atölyeleri Gör",
                PrimaryButtonUrl = "#atolyeler"
            },

            Workshops = workshops
                .Select(w => WorkshopInfo.FromEntity(w, counts.GetValueOrDefault(w.Id)))
                .ToList()
        };

        return View(vm);
    }

    [HttpGet("workshop/{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var workshop = await _workshopService.GetBySlugAsync(slug);

        if (workshop is null)
        {
            return NotFound();
        }

        var vm = await BuildDetailAsync(workshop, new WorkshopRegistrationFormModel());
        vm.RegistrationResult = TempData[ResultKey] as string;

        return View(vm);
    }

    [HttpPost("workshop/{slug}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(string slug, [Bind(Prefix = "Form")] WorkshopRegistrationFormModel form)
    {
        var workshop = await _workshopService.GetBySlugAsync(slug);

        if (workshop is null)
        {
            return NotFound();
        }

        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran.
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[ResultKey] = nameof(WorkshopRegistrationResult.Confirmed);
            return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);
        }

        if (ModelState.IsValid)
        {
            var result = await _workshopService.RegisterAsync(workshop, form);

            switch (result)
            {
                case WorkshopRegistrationResult.Confirmed:
                case WorkshopRegistrationResult.Waitlisted:
                    TempData[ResultKey] = result.ToString();
                    return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);

                case WorkshopRegistrationResult.AlreadyRegistered:
                    ModelState.AddModelError("Form.Email", "Bu e-posta adresiyle bu atölyeye zaten kayıt olunmuş.");
                    break;

                case WorkshopRegistrationResult.Closed:
                    ModelState.AddModelError(string.Empty, "Bu atölyenin kaydı kapandı.");
                    break;
            }
        }

        var vm = await BuildDetailAsync(workshop, form);
        return View(vm);
    }

    private async Task<WorkshopDetailViewModel> BuildDetailAsync(
        Workshop workshop,
        WorkshopRegistrationFormModel form)
    {
        var counts = await _workshopService.GetConfirmedCountsAsync([workshop.Id]);

        return new WorkshopDetailViewModel
        {
            Workshop = WorkshopInfo.FromEntity(workshop, counts.GetValueOrDefault(workshop.Id)),
            Form = form,
            IsRegistrationOpen = _workshopService.IsRegistrationOpen(workshop)
        };
    }
}
