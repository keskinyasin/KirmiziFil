using KirmiziFil.Entities;
using KirmiziFil.Business.Services;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Sitedeki slogan, başlık ve açıklamaların düzenlenmesi.</summary>
[RequirePermission(EditorPermissions.SiteContent)]
[Route("admin/metinler")]
public class SiteContentController : AdminControllerBase
{
    private readonly ISiteContentService _siteContent;

    public SiteContentController(ISiteContentService siteContent)
    {
        _siteContent = siteContent;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? grup, string? dil)
    {
        var english = dil == "en";
        var items = await _siteContent.GetItemsAsync(english);
        var groups = items.Select(i => i.Group).Distinct().ToList();
        var selected = grup is not null && groups.Contains(grup) ? grup : groups.First();

        return View(new SiteContentPageViewModel
        {
            Groups = groups
                .Select(g => new SiteContentGroupTab(g, items.Count(i => i.Group == g && i.IsCustomized)))
                .ToList(),
            SelectedGroup = selected,
            English = english,
            Items = items.Where(i => i.Group == selected).ToList()
        });
    }

    [HttpPost("")]
    public async Task<IActionResult> Save(string grup, string? dil, List<SiteContentEditModel> items)
    {
        var english = dil == "en";
        var current = (await _siteContent.GetItemsAsync(english)).ToDictionary(i => i.Key);
        var changed = 0;

        foreach (var item in items)
        {
            if (!current.TryGetValue(item.Key, out var existing))
            {
                continue;
            }

            var value = (item.Value ?? "").Replace("\r\n", "\n").Trim();

            if (value.Length > SiteContentEditModel.MaxLength)
            {
                Flash($"\"{existing.Label}\" en fazla {SiteContentEditModel.MaxLength} karakter olabilir.", isError: true);
                return RedirectToAction(nameof(Index), new { grup, dil });
            }

            if (value == existing.Value)
            {
                continue;
            }

            await _siteContent.UpdateAsync(item.Key, value, english);
            changed++;
        }

        Flash(changed == 0 ? "Değişiklik yok." : $"{changed} metin güncellendi{(english ? " (İngilizce)" : "")}.");
        return RedirectToAction(nameof(Index), new { grup, dil });
    }

    [HttpPost("sifirla")]
    public async Task<IActionResult> Reset(string key, string grup, string? dil)
    {
        await _siteContent.UpdateAsync(key, null, dil == "en");
        Flash("Metin varsayılan haline döndü.");
        return RedirectToAction(nameof(Index), new { grup, dil });
    }
}
