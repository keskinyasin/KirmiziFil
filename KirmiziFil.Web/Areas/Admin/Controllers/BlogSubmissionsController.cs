using KirmiziFil.Business.Services;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using KirmiziFil.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Ziyaretçilerin sitedeki formdan gönderdiği blog yazıları (kişisel veri: ad, e-posta).
/// Editör yazıyı blog taslağına çevirir ve düzenler; yönetici onaylayınca yayınlanır, gönderene e-posta gider.
/// </summary>
[RequirePermission(EditorPermissions.Blog)]
[Route("admin/blog/gelen")]
public class BlogSubmissionsController : AdminControllerBase
{
    private readonly IBlogSubmissionService _submissions;
    private readonly IBlogPostRepository _posts;
    private readonly ImageStorage _images;

    public BlogSubmissionsController(IBlogSubmissionService submissions, IBlogPostRepository posts, ImageStorage images)
    {
        _submissions = submissions;
        _posts = posts;
        _images = images;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(BlogSubmissionStatus? durum)
    {
        return View(new BlogSubmissionListViewModel
        {
            Items = await _submissions.GetAllAsync(durum),
            Filter = durum,
            Counts = await _submissions.CountByStatusAsync()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var submission = await _submissions.OpenAsync(id);

        if (submission is null)
        {
            return NotFound();
        }

        return View(new BlogSubmissionDetailViewModel
        {
            Submission = submission,
            PostExists = submission.BlogPostId is { } postId && await _posts.GetByIdAsync(postId) is not null,
            HasPhoto = _images.PrivatePath(submission.PhotoPath) is { } file && System.IO.File.Exists(file)
        });
    }

    /// <summary>Gönderenin adıyla blog taslağı oluşturur ve düzenleme ekranını açar.</summary>
    [HttpPost("{id:int}/taslak")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Convert(int id, bool usePhoto = true)
    {
        var submission = await _submissions.GetAsync(id);

        if (submission is null)
        {
            return NotFound();
        }

        // Fotoğraf herkese açık klasöre kopyalanır (asıl dosya gizli klasörde kalır)
        var imageUrl = usePhoto ? _images.PublishPrivate(submission.PhotoPath, "blog") : null;
        var result = await _submissions.ConvertAsync(id, imageUrl, ContentActor);

        if (!result.Succeeded)
        {
            _images.DeleteUpload(imageUrl, "blog");
            Flash(string.Join(" ", result.Errors), isError: true);
            return Redirect($"/admin/blog/gelen/{id}");
        }

        Flash("Blog taslağı oluşturuldu. Düzenle, bitince “Onaya gönder”e bas; yönetici yayınlayınca gönderene e-posta gider.");
        return Redirect($"/admin/blog/{result.Id}");
    }

    [HttpPost("{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Detail(int id, BlogSubmissionStatus status, string? adminNote)
    {
        var result = await _submissions.UpdateAsync(id, status, adminNote);
        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return Redirect($"/admin/blog/gelen/{id}");
    }

    [HttpPost("{id:int}/sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (result, photo) = await _submissions.DeleteAsync(id);

        if (result.Succeeded && _images.PrivatePath(photo) is { } file && System.IO.File.Exists(file))
        {
            try
            {
                System.IO.File.Delete(file);
            }
            catch (IOException)
            {
                // fotoğraf silinemezse kayıt yine silinmiş olur
            }
        }

        Flash(result.Succeeded ? result.Message! : string.Join(" ", result.Errors), !result.Succeeded);
        return result.Succeeded ? Redirect("/admin/blog/gelen") : Redirect($"/admin/blog/gelen/{id}");
    }

    /// <summary>Gönderilen fotoğraf: herkese açık klasörde değil, yalnızca Blog izni olan panel kullanıcısına gösterilir.</summary>
    [HttpGet("{id:int}/foto")]
    public async Task<IActionResult> Photo(int id)
    {
        var submission = await _submissions.GetAsync(id);
        var file = _images.PrivatePath(submission?.PhotoPath);

        if (file is null || !System.IO.File.Exists(file))
        {
            return NotFound();
        }

        var type = Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        Response.Headers.CacheControl = "private, no-store";
        return PhysicalFile(file, type);
    }
}
