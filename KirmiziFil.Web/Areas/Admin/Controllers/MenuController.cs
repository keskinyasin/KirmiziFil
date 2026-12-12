using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Services;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using QRCoder;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Kafedeki vegan menü: başlıklar, yemekler, "bugün yok" ve masalar için QR kodu.</summary>
[RequirePermission(EditorPermissions.Menu)]
[Route("admin/menu")]
public class MenuController : AdminControllerBase
{
    private readonly IMenuService _menu;
    private readonly EmailOptions _site;

    public MenuController(IMenuService menu, IOptions<EmailOptions> site)
    {
        _menu = menu;
        _site = site.Value;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(await _menu.GetAsync(includeHidden: true));
    }

    [HttpPost("onerilen")]
    public async Task<IActionResult> AddSuggested()
    {
        var count = await _menu.AddSuggestedCategoriesAsync();
        Flash(count > 0 ? $"{count} başlık eklendi. Şimdi yemekleri ekleyebilirsin." : "Zaten başlıklar var.");
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Başlıklar ----------------

    [HttpGet("baslik/yeni")]
    public IActionResult NewCategory()
    {
        return View("Category", new MenuCategoryEditViewModel());
    }

    [HttpGet("baslik/{id:int}")]
    public async Task<IActionResult> Category(int id)
    {
        var category = await _menu.GetCategoryAsync(id);

        if (category is null)
        {
            return NotFound();
        }

        return View(new MenuCategoryEditViewModel { Id = id, Form = MenuCategoryFormModel.FromDto(category), ItemCount = category.Items.Count });
    }

    [HttpPost("baslik/yeni")]
    public Task<IActionResult> NewCategory([Bind(Prefix = "Form")] MenuCategoryFormModel form) => SaveCategory(null, form);

    [HttpPost("baslik/{id:int}")]
    public Task<IActionResult> Category(int id, [Bind(Prefix = "Form")] MenuCategoryFormModel form) => SaveCategory(id, form);

    private async Task<IActionResult> SaveCategory(int? id, MenuCategoryFormModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _menu.SaveCategoryAsync(id, form.ToDto());

            if (result.Succeeded)
            {
                Flash($"“{form.Name.Trim()}” kaydedildi.");
                return Redirect($"/admin/menu#baslik-{result.Id}");
            }

            AddModelErrors(result.Errors);
        }

        return View("Category", new MenuCategoryEditViewModel { Id = id, Form = form });
    }

    [HttpPost("baslik/{id:int}/sil")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var result = await _menu.DeleteCategoryAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("baslik/{id:int}/tasi")]
    public async Task<IActionResult> MoveCategory(int id, int yon)
    {
        await _menu.MoveCategoryAsync(id, yon);
        return Redirect($"/admin/menu#baslik-{id}");
    }

    // ---------------- Yemekler ----------------

    [HttpGet("yemek/yeni")]
    public async Task<IActionResult> NewItem(int? baslik)
    {
        var categories = await _menu.GetAsync(includeHidden: true);

        if (categories.Count == 0)
        {
            Flash("Önce bir başlık ekle (örn. Çorbalar).", isError: true);
            return RedirectToAction(nameof(Index));
        }

        return View("Item", new MenuItemEditViewModel
        {
            Categories = categories,
            Form = new MenuItemFormModel { CategoryId = baslik ?? categories[0].Id }
        });
    }

    [HttpGet("yemek/{id:int}")]
    public async Task<IActionResult> Item(int id)
    {
        var item = await _menu.GetItemAsync(id);

        if (item is null)
        {
            return NotFound();
        }

        return View(new MenuItemEditViewModel
        {
            Id = id,
            Categories = await _menu.GetAsync(includeHidden: true),
            Form = MenuItemFormModel.FromDto(item)
        });
    }

    [HttpPost("yemek/yeni")]
    public Task<IActionResult> NewItem([Bind(Prefix = "Form")] MenuItemFormModel form) => SaveItem(null, form);

    [HttpPost("yemek/{id:int}")]
    public Task<IActionResult> Item(int id, [Bind(Prefix = "Form")] MenuItemFormModel form) => SaveItem(id, form);

    private async Task<IActionResult> SaveItem(int? id, MenuItemFormModel form)
    {
        if (!form.TryParsePrice(out var price))
        {
            ModelState.AddModelError("Form.Price", "Fiyatı sayı olarak yaz, örn. 85 ya da 85,50.");
        }

        if (ModelState.IsValid)
        {
            var result = await _menu.SaveItemAsync(id, form.ToDto(price));

            if (result.Succeeded)
            {
                Flash($"“{form.Name.Trim()}” kaydedildi.");
                return Redirect($"/admin/menu#yemek-{result.Id}");
            }

            AddModelErrors(result.Errors);
        }

        return View("Item", new MenuItemEditViewModel
        {
            Id = id,
            Categories = await _menu.GetAsync(includeHidden: true),
            Form = form
        });
    }

    [HttpPost("yemek/{id:int}/sil")]
    public async Task<IActionResult> DeleteItem(int id)
    {
        var result = await _menu.DeleteItemAsync(id);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>"Bugün yok" / "Menüye geri al" — tek dokunuş.</summary>
    [HttpPost("yemek/{id:int}/durum")]
    public async Task<IActionResult> SetAvailable(int id, bool available)
    {
        var result = await _menu.SetAvailableAsync(id, available);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/menu#yemek-{id}");
    }

    [HttpPost("yemek/{id:int}/tasi")]
    public async Task<IActionResult> MoveItem(int id, int yon)
    {
        await _menu.MoveItemAsync(id, yon);
        return Redirect($"/admin/menu#yemek-{id}");
    }

    // ---------------- QR kodu ----------------

    /// <summary>Masa kartı: yazdırılabilir; PNG ve SVG indirme.</summary>
    [HttpGet("qr")]
    public IActionResult Qr()
    {
        var url = MenuUrl();

        return View(new MenuQrViewModel
        {
            MenuUrl = url,
            DisplayUrl = new Uri(url).Host.Replace("www.", "") + "/menu",
            SvgMarkup = Svg(url)
        });
    }

    [HttpGet("qr.png")]
    public IActionResult QrPng()
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(MenuUrl(), QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(24);
        return File(png, "image/png", "kirmizifil-menu-qr.png");
    }

    [HttpGet("qr.svg")]
    public IActionResult QrSvg()
    {
        return File(System.Text.Encoding.UTF8.GetBytes(Svg(MenuUrl())), "image/svg+xml", "kirmizifil-menu-qr.svg");
    }

    /// <summary>Sitenin ayarlardaki adresi (yayında kirmizifil.com); QR kodu her zaman menü sayfasını açar.</summary>
    private string MenuUrl() => _site.SiteUrl.TrimEnd('/') + "/menu?utm_source=qr";

    private static string Svg(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        return new SvgQRCode(data).GetGraphic(10);
    }
}
