using KirmiziFil.Web.Localization;
using KirmiziFil.Business.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

[Route("oneriler")]
public class SuggestionsController : Controller
{
    private const string SuccessKey = "SuggestionSent";
    private const string FormFragment = "yaz";

    private readonly ISuggestionService _suggestions;
    private readonly ISiteContentService _siteContent;

    public SuggestionsController(ISuggestionService suggestions, ISiteContentService siteContent)
    {
        _suggestions = suggestions;
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = await BuildViewModelAsync(new SuggestionFormModel());
        vm.SubmitSucceeded = TempData[SuccessKey] is true;
        return View(vm);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] SuggestionFormModel form)
    {
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[SuccessKey] = true;
            return RedirectToAction(nameof(Index), null, null, FormFragment);
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(form));
        }

        await _suggestions.CreateAsync(form.ToDto());

        TempData[SuccessKey] = true;
        return RedirectToAction(nameof(Index), null, null, FormFragment);
    }

    private async Task<SuggestionPageViewModel> BuildViewModelAsync(SuggestionFormModel form)
    {
        var texts = await _siteContent.GetTextsAsync();

        return new SuggestionPageViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = texts["suggestions.hero.title"],
                Description = texts["suggestions.hero.description"],
                Color = "green",
                PrimaryButtonText = SiteCulture.T("Hemen Yaz"),
                PrimaryButtonUrl = "#" + FormFragment
            },
            Form = form
        };
    }
}
