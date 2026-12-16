using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.Localization;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Topluluk (/topluluk): katılma yolları, gönüllü başvurusu, Gönüllü Taahhütnamesi ve destekçi üyelik.</summary>
public class CommunityController : Controller
{
    private const string SuccessKey = "CommunitySucceeded";

    private readonly ICommunityService _community;
    private readonly ISiteContentService _siteContent;

    public CommunityController(ICommunityService community, ISiteContentService siteContent)
    {
        _community = community;
        _siteContent = siteContent;
    }

    [HttpGet("topluluk")]
    public async Task<IActionResult> Index()
    {
        var texts = await _siteContent.GetTextsAsync();
        var link = texts["community.group.link"].Trim();

        return View(new CommunityPageViewModel
        {
            Hero = new PageHeroViewModel
            {
                Eyebrow = texts["community.hero.eyebrow"],
                Title = texts["community.hero.title"],
                Description = texts["community.hero.description"],
                Color = "yellow",
                PrimaryButtonText = SiteCulture.T("Gönüllü Ol"),
                PrimaryButtonUrl = "/topluluk/gonullu-ol",
                SecondaryButtonText = SiteCulture.T("Destekçi Üye Ol"),
                SecondaryButtonUrl = "/topluluk/uyelik"
            },
            GroupLink = link.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? link : null,
            Newsletter = new NewsletterBoxViewModel
            {
                ReturnUrl = "/topluluk",
                Message = TempData["NewsletterMessage"] as string,
                IsError = TempData["NewsletterError"] is true
            }
        });
    }

    /// <summary>Eski bağlantı (/community) ve İngilizce adres.</summary>
    [HttpGet("community")]
    public IActionResult LegacyIndex() => RedirectPermanent("/topluluk");

    [HttpGet("topluluk/gonullu-ol")]
    public IActionResult Volunteer() => View("Apply", FormPage(CommunityApplicationType.Volunteer, new CommunityApplicationFormModel()));

    [HttpPost("topluluk/gonullu-ol")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Volunteer([Bind(Prefix = "Form")] CommunityApplicationFormModel form) =>
        SubmitAsync(CommunityApplicationType.Volunteer, form, "/topluluk/gonullu-ol");

    [HttpGet("topluluk/uyelik")]
    public IActionResult Membership() => View("Apply", FormPage(CommunityApplicationType.Member, new CommunityApplicationFormModel()));

    [HttpPost("topluluk/uyelik")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Membership([Bind(Prefix = "Form")] CommunityApplicationFormModel form) =>
        SubmitAsync(CommunityApplicationType.Member, form, "/topluluk/uyelik");

    [HttpGet("topluluk/gonullu-taahhutnamesi")]
    public async Task<IActionResult> Commitment()
    {
        var texts = await _siteContent.GetTextsAsync();

        return View("~/Views/Legal/Text.cshtml", new TextPageViewModel
        {
            Eyebrow = SiteCulture.T("Topluluk"),
            Title = texts["volunteer.commitment.title"],
            Text = texts["volunteer.commitment.text"],
            Links = [("/topluluk/gonullu-ol", SiteCulture.T("Gönüllü başvurusu →"))]
        });
    }

    private async Task<IActionResult> SubmitAsync(CommunityApplicationType type, CommunityApplicationFormModel form, string url)
    {
        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[SuccessKey] = true;
            return Redirect(url + "#form");
        }

        if (string.IsNullOrWhiteSpace(form.Phone) && string.IsNullOrWhiteSpace(form.Email))
        {
            ModelState.AddModelError("Form.Phone", SiteCulture.T("Sana ulaşabilmemiz için telefon ya da e-posta yaz."));
        }

        if (type == CommunityApplicationType.Volunteer)
        {
            if (form.Areas.Count == 0)
            {
                ModelState.AddModelError("Form.Areas", SiteCulture.T("En az bir alan seç."));
            }

            if (!form.CommitmentAccepted)
            {
                ModelState.AddModelError("Form.CommitmentAccepted", SiteCulture.T("Gönüllü olmak için taahhütnameyi kabul etmelisin."));
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Apply", FormPage(type, form));
        }

        await _community.CreateAsync(form.ToDto(type));

        TempData[SuccessKey] = true;
        return Redirect(url + "#form");
    }

    private CommunityFormPageViewModel FormPage(CommunityApplicationType type, CommunityApplicationFormModel form) => new()
    {
        Type = type,
        Form = form,
        Areas = _community.VolunteerAreas,
        Availabilities = _community.Availabilities,
        Plans = _community.MemberPlans,
        SubmitSucceeded = TempData[SuccessKey] is true
    };
}
