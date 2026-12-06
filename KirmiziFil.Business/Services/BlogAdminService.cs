using System.Net;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Content;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public partial class BlogAdminService : IBlogAdminService
{
    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagPattern();

    private readonly IBlogPostRepository _repository;

    public BlogAdminService(IBlogPostRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<BlogPostAdminListItemDto>> GetAllAsync(BlogActorDto actor)
    {
        var posts = await _repository.GetAllForAdminAsync();

        return posts.Select(p => new BlogPostAdminListItemDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            Category = p.Category,
            Author = p.Author,
            ImageUrl = p.ImageUrl,
            State = StateOf(p),
            PublishedAt = p.PublishedAt,
            CreatedAt = p.CreatedAt,
            SubmittedAt = p.SubmittedAt,
            CanEdit = CanEdit(p, actor)
        }).ToList();
    }

    public async Task<BlogPostEditorDto?> GetForEditAsync(int id, BlogActorDto actor)
    {
        var post = await _repository.GetByIdAsync(id);

        if (post is null)
        {
            return null;
        }

        return new BlogPostEditorDto
        {
            Id = post.Id,
            State = StateOf(post),
            ReviewNote = post.ReviewNote,
            SubmittedAt = post.SubmittedAt,
            CanEdit = CanEdit(post, actor),
            Post = new BlogPostEditDto
            {
                Title = post.Title,
                Slug = post.Slug,
                Summary = post.Summary,
                Category = post.Category,
                Author = post.Author,
                ImageUrl = post.ImageUrl,
                Content = BlogContentSanitizer.Sanitize(post.Content),
                PublishedAt = post.PublishedAt
            }
        };
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        return await _repository.GetAllCategoriesAsync();
    }

    public async Task<OperationResultDto> CreateAsync(BlogPostEditDto dto, BlogSaveAction action, BlogActorDto actor)
    {
        var post = new BlogPost { CreatedByUserId = actor.UserId };

        var error = await ApplyContentAsync(post, dto, null)
                    ?? ApplyAction(post, dto, action, null, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.AddAsync(post);
        return OperationResultDto.Ok(post.Id);
    }

    public async Task<OperationResultDto> UpdateAsync(
        int id, BlogPostEditDto dto, BlogSaveAction action, string? reviewNote, BlogActorDto actor)
    {
        var post = await _repository.GetByIdAsync(id);

        if (post is null)
        {
            return OperationResultDto.Fail("Yazı bulunamadı.");
        }

        if (!CanEdit(post, actor))
        {
            return OperationResultDto.Fail("Bu yazıyı düzenleme yetkin yok. Yayındaki yazıları yalnızca yöneticiler düzenleyebilir.");
        }

        var error = await ApplyContentAsync(post, dto, id)
                    ?? ApplyAction(post, dto, action, reviewNote, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.SaveAsync();
        return OperationResultDto.Ok(post.Id);
    }

    public async Task<OperationResultDto> DeleteAsync(int id, BlogActorDto actor)
    {
        var post = await _repository.GetByIdAsync(id);

        if (post is null)
        {
            return OperationResultDto.Fail("Yazı bulunamadı.");
        }

        if (!CanEdit(post, actor))
        {
            return OperationResultDto.Fail("Bu yazıyı silme yetkin yok.");
        }

        await _repository.DeleteAsync(post);
        return OperationResultDto.Ok();
    }

    public Task<int> CountPendingReviewAsync()
    {
        return _repository.CountPendingReviewAsync();
    }

    /// <summary>Yönetici her yazıyı; editör yalnızca kendi yazdığı ve yayında olmayan yazıları düzenler.</summary>
    private static bool CanEdit(BlogPost post, BlogActorDto actor)
    {
        return actor.IsAdmin || (!post.IsPublished && post.CreatedByUserId == actor.UserId);
    }

    private static BlogPostState StateOf(BlogPost post)
    {
        if (post.IsPublished)
        {
            return post.PublishedAt > DateTime.Now ? BlogPostState.Scheduled : BlogPostState.Published;
        }

        return post.ReviewStatus switch
        {
            BlogReviewStatus.PendingReview => BlogPostState.PendingReview,
            BlogReviewStatus.ChangesRequested => BlogPostState.ChangesRequested,
            _ => BlogPostState.Draft
        };
    }

    /// <summary>Düğmeye göre yayın/onay durumunu ayarlar; hata varsa mesajını döner.</summary>
    private static string? ApplyAction(BlogPost post, BlogPostEditDto dto, BlogSaveAction action, string? reviewNote, BlogActorDto actor)
    {
        switch (action)
        {
            case BlogSaveAction.SaveDraft:
                // Düzeltme istenmiş yazıyı editör kaydederken not görünür kalsın.
                if (!(post.ReviewStatus == BlogReviewStatus.ChangesRequested && !actor.IsAdmin && !post.IsPublished))
                {
                    post.ReviewStatus = BlogReviewStatus.Draft;
                }

                post.IsPublished = false;
                post.PublishedAt = dto.PublishedAt;
                return null;

            case BlogSaveAction.SubmitForReview:
                if (post.IsPublished)
                {
                    return "Yayındaki bir yazı onaya gönderilemez.";
                }

                post.ReviewStatus = BlogReviewStatus.PendingReview;
                post.ReviewNote = null;
                post.SubmittedAt = DateTime.Now;
                post.PublishedAt = dto.PublishedAt;
                return null;

            case BlogSaveAction.Publish:
                if (!actor.IsAdmin)
                {
                    return "Yazıları yalnızca yöneticiler yayınlayabilir; yazını onaya gönder.";
                }

                post.IsPublished = true;
                post.PublishedAt = dto.PublishedAt ?? post.PublishedAt ?? DateTime.Now;
                post.ReviewStatus = BlogReviewStatus.Draft;
                post.ReviewNote = null;
                return null;

            case BlogSaveAction.RequestChanges:
                if (!actor.IsAdmin)
                {
                    return "Bu işlemi yalnızca yöneticiler yapabilir.";
                }

                if (string.IsNullOrWhiteSpace(reviewNote))
                {
                    return "Düzeltme isterken editöre ne yapması gerektiğini bir notla yaz.";
                }

                if (reviewNote.Length > 1000)
                {
                    return "Not en fazla 1000 karakter olabilir.";
                }

                post.IsPublished = false;
                post.ReviewStatus = BlogReviewStatus.ChangesRequested;
                post.ReviewNote = reviewNote.Trim();
                post.PublishedAt = dto.PublishedAt;
                return null;

            default:
                return "Geçersiz işlem.";
        }
    }

    /// <summary>Formdaki metin alanlarını yazıya uygular; hata varsa mesajını döner.</summary>
    private async Task<string?> ApplyContentAsync(BlogPost post, BlogPostEditDto dto, int? id)
    {
        var content = BlogContentSanitizer.Sanitize(dto.Content);
        var plainText = WebUtility.HtmlDecode(TagPattern().Replace(content, "")).Trim();

        if (plainText.Length == 0 && !content.Contains("<img", StringComparison.OrdinalIgnoreCase))
        {
            return "Yazının içeriği boş olamaz.";
        }

        var slug = SlugGenerator.From(string.IsNullOrWhiteSpace(dto.Slug) ? dto.Title : dto.Slug);

        if (slug.Length == 0)
        {
            return "Başlıktan bir adres üretilemedi; adres alanını elle doldur.";
        }

        // Adres boş bırakıldıysa ve başkası kullanıyorsa sonuna sayı eklenir; elle yazıldıysa uyarılır.
        if (await _repository.SlugExistsAsync(slug, id))
        {
            if (!string.IsNullOrWhiteSpace(dto.Slug))
            {
                return $"\"{slug}\" adresi başka bir yazıda kullanılıyor.";
            }

            var baseSlug = slug.Length > SlugGenerator.MaxLength - 4 ? slug[..(SlugGenerator.MaxLength - 4)] : slug;
            var n = 2;

            do
            {
                slug = $"{baseSlug}-{n++}";
            }
            while (await _repository.SlugExistsAsync(slug, id));
        }

        post.Title = dto.Title.Trim();
        post.Slug = slug;
        post.Summary = dto.Summary.Trim();
        post.Category = dto.Category.Trim();
        post.Author = dto.Author.Trim();
        post.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();
        post.Content = content;

        return null;
    }
}
