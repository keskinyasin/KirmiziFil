using KirmiziFil.Business.Services;
using KirmiziFil.Web.Localization;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>Manifesto ve yasal metinler (/manifesto, /kvkk, /gizlilik, /kullanim-sartlari). Metinler panelden düzenlenir.</summary>
public class LegalController : Controller
{
    private readonly ISiteContentService _siteContent;

    public LegalController(ISiteContentService siteContent)
    {
        _siteContent = siteContent;
    }

    [HttpGet("manifesto")]
    public async Task<IActionResult> Manifesto()
    {
        var texts = await _siteContent.GetTextsAsync();

        return View("Text", new TextPageViewModel
        {
            Eyebrow = "Kırmızı Fil",
            Title = texts["manifesto.title"],
            Text = texts["manifesto.text"],
            Links = [("/topluluk", SiteCulture.T("Topluluğa katıl →"))]
        });
    }

    [HttpGet("kvkk")]
    public Task<IActionResult> Kvkk() => LegalAsync("legal.kvkk");

    [HttpGet("gizlilik")]
    public Task<IActionResult> Privacy() => LegalAsync("legal.privacy");

    [HttpGet("kullanim-sartlari")]
    public Task<IActionResult> Terms() => LegalAsync("legal.terms");

    private async Task<IActionResult> LegalAsync(string key)
    {
        var texts = await _siteContent.GetTextsAsync();
        var email = texts["legal.controller.email"];

        var values = new Dictionary<string, string>
        {
            ["unvan"] = texts["legal.controller.name"],
            ["adres"] = texts["legal.controller.address"],
            ["eposta"] = email.Contains('@') && !email.Contains('[') ? $"[{email}](mailto:{email})" : email,
            ["barindirma"] = texts["legal.hosting"],
            ["guncelleme"] = texts["legal.updated"]
        };

        var links = new List<(string Url, string Text)>
        {
            ("/kvkk", texts["legal.kvkk.title"]),
            ("/gizlilik", texts["legal.privacy.title"]),
            ("/kullanim-sartlari", texts["legal.terms.title"])
        };

        return View("Text", new TextPageViewModel
        {
            Eyebrow = SiteCulture.T("Yasal"),
            Title = texts[key + ".title"],
            Text = texts[key + ".text"],
            Values = values,
            Links = links.Where(l => !l.Url.EndsWith(key == "legal.kvkk" ? "kvkk" : key == "legal.privacy" ? "gizlilik" : "sartlari")).ToList()
        });
    }
}
