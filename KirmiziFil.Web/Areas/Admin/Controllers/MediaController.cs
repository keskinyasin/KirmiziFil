using KirmiziFil.Entities;
using KirmiziFil.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>Atölye ve etkinlik kapak görselleri için yükleme. JSON döner: { url } ya da { error }.</summary>
[RequirePermission(EditorPermissions.Blog | EditorPermissions.Workshops | EditorPermissions.Courses | EditorPermissions.Events | EditorPermissions.SecondHand)]
[Route("admin/gorsel")]
public class MediaController : AdminControllerBase
{
    private static readonly HashSet<string> Folders = new() { "blog", "atolye", "etkinlik", "ikinci-el" };

    private readonly ImageStorage _images;

    public MediaController(ImageStorage images)
    {
        _images = images;
    }

    [HttpPost("")]
    [RequestSizeLimit(ImageStorage.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, string? klasor)
    {
        if (klasor is null || !Folders.Contains(klasor))
        {
            return BadRequest(new { error = "Geçersiz klasör." });
        }

        var (url, error) = await _images.SaveAsync(file, klasor);

        return error is null
            ? Json(new { url })
            : BadRequest(new { error });
    }
}
