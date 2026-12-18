using KirmiziFil.Web.Localization;
using KirmiziFil.Business.Services;
using KirmiziFil.Web.Helpers;
using KirmiziFil.Business.Visitors;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// Kurslar: haftalık ders programıyla ilerleyen, atölye altyapısını (kayıt, bekleme listesi) kullanan eğitimler.
/// Görünümler atölyelerle ortaktır (Views/Workshop).
/// </summary>
[Route("kurslar")]
public class CoursesController : Controller
{
    private const string ResultKey = "CourseRegistrationResult";
    private const string FormFragment = "kayit";
    private const string IndexView = "~/Views/Workshop/Index.cshtml";
    private const string DetailView = "~/Views/Workshop/Detail.cshtml";

    private readonly IWorkshopService _workshopService;
    private readonly ISiteContentService _siteContent;

    public CoursesController(IWorkshopService workshopService, ISiteContentService siteContent)
    {
        _workshopService = workshopService;
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var courses = await _workshopService.GetOpenWorkshopsAsync(WorkshopKind.Course);
        var texts = await _siteContent.GetTextsAsync();

        var vm = new WorkshopIndexViewModel
        {
            IsCourse = true,
            Hero = new PageHeroViewModel
            {
                Title = texts["courses.hero.title"],
                Description = texts["courses.hero.description"],
                Color = "blue",
                PrimaryButtonText = SiteCulture.T("Kursları Gör"),
                PrimaryButtonUrl = "#atolyeler"
            },
            Workshops = courses.Select(WorkshopInfo.FromDto).ToList()
        };

        return View(IndexView, vm);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var course = await _workshopService.GetBySlugAsync(slug, WorkshopKind.Course);

        if (course is null)
        {
            return NotFound();
        }

        var vm = BuildDetail(course, new RegistrationFormModel());
        vm.RegistrationResult = TempData[ResultKey] as string;
        vm.ReminderToken = TempData[VisitorKeys.ReminderToken] as string;
        vm.Payment = PaymentNotice.Read(TempData);

        return View(DetailView, vm);
    }

    [HttpPost("{slug}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(string slug, [Bind(Prefix = "Form")] RegistrationFormModel form, [FromServices] IVisitorTokenService tokens,
        [FromServices] IPaymentService payments)
    {
        var course = await _workshopService.GetBySlugAsync(slug, WorkshopKind.Course);

        if (course is null)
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
        if (course.DepositAmount > 0 && !form.DepositTermsAccepted)
        {
            ModelState.AddModelError("Form.DepositTermsAccepted", SiteCulture.T("Devam etmek için rezervasyon ücretinin iade edilmediğini kabul ettiğini işaretlemelisin."));
        }

        if (ModelState.IsValid)
        {
            var result = await _workshopService.RegisterAsync(slug, form.ToDto(), WorkshopKind.Course);

            switch (result)
            {
                case RegistrationResult.Confirmed:
                case RegistrationResult.Waitlisted:
                    TempData[ResultKey] = result.ToString();
                    TempData[VisitorKeys.ReminderToken] = tokens.CreateActivityToken(RegistrationTarget.Workshop, course.Id, form.Email);
                    await PaymentNotice.StoreAsync(TempData, payments, RegistrationTarget.Workshop, course.Id, form.Email);
                    return RedirectToAction(nameof(Detail), null, new { slug }, FormFragment);

                case RegistrationResult.AlreadyRegistered:
                    ModelState.AddModelError("Form.Email", SiteCulture.T("Bu e-posta adresiyle bu kursa zaten kayıt olunmuş."));
                    break;

                case RegistrationResult.Closed:
                    ModelState.AddModelError(string.Empty, SiteCulture.T("Bu kursun kaydı kapandı."));
                    break;
            }
        }

        return View(DetailView, BuildDetail(course, form));
    }

    private static WorkshopDetailViewModel BuildDetail(WorkshopDto course, RegistrationFormModel form)
    {
        return new WorkshopDetailViewModel
        {
            IsCourse = true,
            Workshop = WorkshopInfo.FromDto(course),
            Form = form,
            IsRegistrationOpen = course.IsRegistrationOpen
        };
    }
}
