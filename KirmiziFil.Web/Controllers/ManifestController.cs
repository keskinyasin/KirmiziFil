using KirmiziFil.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

/// <summary>
/// Uygulama bilgisi (ana ekrana ekle). Simgeler panelden (Görseller → Site simgesi) değiştirilebildiği için
/// sabit manifest.json yerine buradan üretilir.
/// </summary>
public class ManifestController : Controller
{
    private readonly ISiteImageService _siteImages;

    public ManifestController(ISiteImageService siteImages)
    {
        _siteImages = siteImages;
    }

    [HttpGet("/manifest.webmanifest")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Index()
    {
        var images = await _siteImages.GetAsync();
        var icon192 = images.Icon(192);

        var manifest = new
        {
            name = "Kırmızı Fil",
            short_name = "Kırmızı Fil",
            description = "Tamir, atölyeler, kurslar, etkinlikler ve Vegan Food. Kayıtlarını gör, hatırlatmaları telefonuna al.",
            lang = "tr",
            id = "/",
            start_url = "/",
            scope = "/",
            display = "standalone",
            orientation = "portrait",
            theme_color = "#C94F3D",
            background_color = "#FFFFFF",
            categories = new[] { "lifestyle", "education" },
            icons = new object[]
            {
                new { src = icon192, sizes = "192x192", type = "image/png", purpose = "any" },
                new { src = images.Icon(512), sizes = "512x512", type = "image/png", purpose = "any" },
                new { src = images.Icon(512, maskable: true), sizes = "512x512", type = "image/png", purpose = "maskable" }
            },
            shortcuts = new object[]
            {
                new { name = "Kayıtlarım", url = "/kayitlarim", icons = new[] { new { src = icon192, sizes = "192x192" } } },
                new { name = "Takvim", url = "/takvim" },
                new { name = "Etkinlikler", url = "/etkinlikler" },
                new { name = "Atölyeler", url = "/atolyeler" },
                new { name = "Kurslar", url = "/kurslar" }
            }
        };

        var json = Json(manifest, new System.Text.Json.JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        json.ContentType = "application/manifest+json; charset=utf-8";
        return json;
    }
}
