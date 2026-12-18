using KirmiziFil.Business.Content;
using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using KirmiziFil.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Site görselleri: logo, site simgesi, paylaşım görseli, ana sayfa ve sayfa başlıkları. Yalnızca Yönetici.</summary>
[Route("admin/gorseller")]
[Authorize(Roles = AppRoles.Admin)]
public class SiteImagesController : AdminControllerBase
{
    private const string Folder = "site";

    private readonly ISiteImageService _siteImages;
    private readonly ImageStorage _storage;

    public SiteImagesController(ISiteImageService siteImages, ImageStorage storage)
    {
        _siteImages = siteImages;
        _storage = storage;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var images = await _siteImages.GetAsync();

        return View(new SiteImagesPageViewModel
        {
            Slots = SiteImageKeys.All
                .Select(d => new SiteImageSlotViewModel
                {
                    Definition = d,
                    Url = d.Kind == SiteImageKind.Icon ? images.Icon(512) : images.Url(d.Key),
                    IsCustom = images.IsCustom(d.Key)
                })
                .ToList()
        });
    }

    [HttpPost("yukle")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(7 * ImageStorage.MaxBytes)]
    public async Task<IActionResult> Upload(string key, IFormFile? file)
    {
        var definition = SiteImageKeys.Find(key);

        if (definition is null)
        {
            return NotFound();
        }

        string? url;
        string? error;

        if (definition.Kind == SiteImageKind.Icon)
        {
            // Boyutlar tarayıcıda üretilir: icon-16, icon-32 … icon-maskable-512
            var files = ImageStorage.IconSizes.ToDictionary(s => s, s => Request.Form.Files.GetFile("icon-" + s));
            (url, error) = await _storage.SaveIconSetAsync(files, Folder);
        }
        else
        {
            (url, error) = await _storage.SaveAsync(file, Folder);
        }

        if (error is not null)
        {
            Flash(error, isError: true);
            return Redirect(Url.Action(nameof(Index))! + "#" + Anchor(key));
        }

        var current = await _siteImages.GetAsync();
        var old = current.IsCustom(key) ? current.Url(key) : null;
        await _siteImages.SetAsync(key, url!);
        _storage.DeleteUpload(old, Folder);

        Flash($"{definition.Label} değiştirildi. Sitede hemen görünür (tarayıcı eski simgeyi bir süre gösterebilir).");
        return Redirect(Url.Action(nameof(Index))! + "#" + Anchor(key));
    }

    [HttpPost("varsayilan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(string key)
    {
        var definition = SiteImageKeys.Find(key);

        if (definition is null)
        {
            return NotFound();
        }

        var removed = await _siteImages.ResetAsync(key);
        _storage.DeleteUpload(removed, Folder);

        Flash(definition.DefaultUrl is null && definition.Kind != SiteImageKind.Logo
            ? $"{definition.Label} kaldırıldı."
            : $"{definition.Label} varsayılana döndü.");
        return Redirect(Url.Action(nameof(Index))! + "#" + Anchor(key));
    }

    public static string Anchor(string key) => "gorsel-" + key.Replace('.', '-');
}
