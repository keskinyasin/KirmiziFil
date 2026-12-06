using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using KirmiziFil.Web.Areas.Admin.Models;
using KirmiziFil.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

/// <summary>
/// Blog yazıları: liste, ekleme, düzenleme, onay akışı, silme ve görsel yükleme.
/// Editör yazar ve onaya gönderir; yönetici onaylayıp yayınlar ya da düzeltme ister.
/// </summary>
[RequirePermission(EditorPermissions.Blog)]
[Route("admin/blog")]
public class BlogController : AdminControllerBase
{
    private readonly IBlogAdminService _blog;
    private readonly ImageStorage _images;

    public BlogController(IBlogAdminService blog, ImageStorage images)
    {
        _blog = blog;
        _images = images;
    }

    private ContentActorDto Actor => new() { UserId = CurrentUserId, IsAdmin = User.IsInRole(AppRoles.Admin) };

    [HttpGet("")]
    public async Task<IActionResult> Index(ContentState? durum)
    {
        var all = await _blog.GetAllAsync(Actor);

        return View(new BlogListViewModel
        {
            AllPosts = all,
            Filter = durum,
            Posts = durum is null ? all : all.Where(p => p.State == durum).ToList()
        });
    }

    [HttpGet("yeni")]
    public async Task<IActionResult> Create()
    {
        var form = new BlogPostFormModel
        {
            Author = User.FindFirst(AppClaimTypes.DisplayName)?.Value ?? ""
        };

        return View("Edit", await BuildNewViewModelAsync(form));
    }

    [HttpPost("yeni")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] BlogPostFormModel form, ContentSaveAction saveAction)
    {
        if (!ModelState.IsValid)
        {
            return View("Edit", await BuildNewViewModelAsync(form));
        }

        var result = await _blog.CreateAsync(form.ToDto(), saveAction, Actor);

        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            return View("Edit", await BuildNewViewModelAsync(form));
        }

        Flash(MessageFor(saveAction, form.PublishedAt));

        return saveAction == ContentSaveAction.SubmitForReview
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id = result.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var editor = await _blog.GetForEditAsync(id, Actor);

        if (editor is null)
        {
            return NotFound();
        }

        if (!editor.CanEdit)
        {
            Flash("Bu yazıyı düzenleme yetkin yok. Editörler yalnızca kendi yazdıkları ve henüz yayınlanmamış yazıları düzenleyebilir.", isError: true);
            return RedirectToAction(nameof(Index));
        }

        return View(await BuildViewModelAsync(editor, BlogPostFormModel.FromDto(editor.Post), null));
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(Prefix = "Form")] BlogPostFormModel form,
        ContentSaveAction saveAction,
        string? reviewNote)
    {
        var editor = await _blog.GetForEditAsync(id, Actor);

        if (editor is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(editor, form, reviewNote));
        }

        var result = await _blog.UpdateAsync(id, form.ToDto(), saveAction, reviewNote, Actor);

        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            return View(await BuildViewModelAsync(editor, form, reviewNote));
        }

        Flash(MessageFor(saveAction, form.PublishedAt));

        // Onay/ret kararından ya da onaya gönderdikten sonra listeye dön.
        return saveAction is ContentSaveAction.SubmitForReview or ContentSaveAction.RequestChanges
               || (saveAction == ContentSaveAction.Publish && editor.State == ContentState.PendingReview)
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:int}/sil")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _blog.DeleteAsync(id, Actor);
        Flash(result.Succeeded ? "Yazı silindi." : string.Join(" ", result.Errors), !result.Succeeded);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Editör ve kapak görseli için yükleme. JSON döner: { url } ya da { error }.</summary>
    [HttpPost("gorsel")]
    [RequestSizeLimit(ImageStorage.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> UploadImage(IFormFile? file)
    {
        var (url, error) = await _images.SaveAsync(file, "blog");

        return error is null
            ? Json(new { url })
            : BadRequest(new { error });
    }

    private static string MessageFor(ContentSaveAction action, DateTime? publishAt) => action switch
    {
        ContentSaveAction.SubmitForReview => "Yazı onaya gönderildi. Yönetici onaylayınca yayına girecek.",
        ContentSaveAction.Publish when publishAt > DateTime.Now => "Yazı zamanlandı; tarihi gelince yayına girecek.",
        ContentSaveAction.Publish => "Yazı yayında.",
        ContentSaveAction.RequestChanges => "Düzeltme isteği editöre iletildi.",
        _ => "Taslak kaydedildi."
    };

    private async Task<BlogEditViewModel> BuildNewViewModelAsync(BlogPostFormModel form)
    {
        return new BlogEditViewModel
        {
            Form = form,
            Categories = await _blog.GetCategoriesAsync(),
            IsAdmin = Actor.IsAdmin
        };
    }

    private async Task<BlogEditViewModel> BuildViewModelAsync(BlogPostEditorDto editor, BlogPostFormModel form, string? newReviewNote)
    {
        return new BlogEditViewModel
        {
            Id = editor.Id,
            Form = form,
            Categories = await _blog.GetCategoriesAsync(),
            LiveUrl = editor.State == ContentState.Published ? "/blog/" + editor.Post.Slug : null,
            State = editor.State,
            ReviewNote = editor.ReviewNote,
            SubmittedAt = editor.SubmittedAt,
            IsAdmin = Actor.IsAdmin,
            NewReviewNote = newReviewNote
        };
    }

    private void AddErrors(IEnumerable<string> errors)
    {
        foreach (var error in errors)
        {
            ModelState.AddModelError("", error);
        }
    }
}
