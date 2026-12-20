using System.Net;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Translation;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

public partial class BlogAdminService : IBlogAdminService
{
    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagPattern();

    private readonly IBlogPostRepository _repository;
    private readonly IReviewNotifier _reviews;
    private readonly IBlogSubmissionPublishNotifier _submissions;
    private readonly ITranslationService _translation;

    public BlogAdminService(IBlogPostRepository repository, IReviewNotifier reviews, IBlogSubmissionPublishNotifier submissions,
        ITranslationService translation)
    {
        _translation = translation;
        _repository = repository;
        _reviews = reviews;
        _submissions = submissions;
    }

    public async Task<IReadOnlyList<BlogPostAdminListItemDto>> GetAllAsync(ContentActorDto actor)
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
            CanEdit = CanEdit(p, actor),
            HasEnglish = !string.IsNullOrWhiteSpace(p.TitleEn)
        }).ToList();
    }

    public async Task<BlogPostEditorDto?> GetForEditAsync(int id, ContentActorDto actor)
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
                Title = post.DisplayTitle ?? post.Title,
                Slug = post.Slug,
                Summary = post.Summary,
                Category = post.Category,
                Author = post.Author,
                ImageUrl = post.ImageUrl,
                ImageContain = post.ImageContain,
                ImageFocus = post.ImageFocus,
                Content = BlogContentSanitizer.Sanitize(post.Content),
                PublishedAt = post.PublishedAt,
                TitleEn = post.TitleEn,
                SummaryEn = post.SummaryEn,
                ContentEn = post.ContentEn is null ? null : BlogContentSanitizer.Sanitize(post.ContentEn)
            }
        };
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        return await _repository.GetAllCategoriesAsync();
    }

    public async Task<OperationResultDto> CreateAsync(BlogPostEditDto dto, ContentSaveAction action, ContentActorDto actor)
    {
        var post = new BlogPost { CreatedByUserId = actor.UserId };

        var error = await ApplyContentAsync(post, dto, null)
                    ?? ApplyAction(post, dto, action, null, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.AddAsync(post);
        await _reviews.AfterContentSaveAsync(ShareTarget.Blog, post.Id, post.Title, post.CreatedByUserId,
            action, null, actor, wasPending: false);
        return OperationResultDto.Ok(post.Id);
    }

    public async Task<OperationResultDto> UpdateAsync(
        int id, BlogPostEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor)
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

        var wasPending = !post.IsPublished && post.ReviewStatus == ContentReviewStatus.PendingReview;

        var error = await ApplyContentAsync(post, dto, id)
                    ?? ApplyAction(post, dto, action, reviewNote, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await _repository.SaveAsync();
        await _reviews.AfterContentSaveAsync(ShareTarget.Blog, post.Id, post.Title, post.CreatedByUserId,
            action, reviewNote, actor, wasPending);
        // Ziyaretçiden gelen yazıysa ve yayınlandıysa gönderene "Yazın yayında" (bir kez)
        await _submissions.AfterPostSavedAsync(post);
        return OperationResultDto.Ok(post.Id);
    }

    public async Task<OperationResultDto> DeleteAsync(int id, ContentActorDto actor)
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

    private static bool CanEdit(BlogPost post, ContentActorDto actor) => ReviewWorkflow.CanEdit(post, actor);

    /// <summary>Ortak durum + blog'a özel "zamanlandı".</summary>
    private static ContentState StateOf(BlogPost post)
    {
        var state = ReviewWorkflow.StateOf(post);
        return state == ContentState.Published && post.PublishedAt > DateTime.Now ? ContentState.Scheduled : state;
    }

    /// <summary>Onay akışı + blog'a özel yayın tarihi kuralı.</summary>
    private static string? ApplyAction(BlogPost post, BlogPostEditDto dto, ContentSaveAction action, string? reviewNote, ContentActorDto actor)
    {
        var error = ReviewWorkflow.Apply(post, action, reviewNote, actor);

        if (error is not null)
        {
            return error;
        }

        post.PublishedAt = action == ContentSaveAction.Publish
            ? dto.PublishedAt ?? post.PublishedAt ?? DateTime.Now
            : dto.PublishedAt;

        return null;
    }

    private static string? Optional(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length == 0 ? null : text.Length > max ? text[..max] : text;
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

        // Başlıkta Enter ile satır başı: Title tek satır, satırlı hali DisplayTitle
        var displayTitle = TitleText.Display(dto.Title);
        dto.Title = TitleText.SingleLine(dto.Title);

        var (slug, slugError) = await ReviewWorkflow.ResolveSlugAsync(
            dto.Slug, dto.Title, candidate => _repository.SlugExistsAsync(candidate, id));

        if (slugError is not null)
        {
            return slugError;
        }

        // İngilizceyi Türkçeyle eşitle (Türkçe değiştiyse ve İngilizceye elle dokunulmadıysa ya da İngilizce boşsa)
        await new EnglishSync()
            .Add(post.Title, dto.Title, post.TitleEn, dto.TitleEn, v => dto.TitleEn = v, v => { dto.Title = TitleText.SingleLine(v); displayTitle = null; })
            .Add(post.Summary, dto.Summary, post.SummaryEn, dto.SummaryEn, v => dto.SummaryEn = v, v => dto.Summary = v)
            .Add(post.Content, content, post.ContentEn, dto.ContentEn is null ? null : BlogContentSanitizer.Sanitize(dto.ContentEn),
                v => dto.ContentEn = v, v => content = BlogContentSanitizer.Sanitize(v), html: true)
            .ApplyAsync(_translation);

        post.Title = dto.Title.Trim();
        post.DisplayTitle = displayTitle;
        post.Slug = slug!;
        post.Summary = dto.Summary.Trim();
        post.Category = dto.Category.Trim();
        post.Author = dto.Author.Trim();
        CoverImage.Apply(post, dto.ImageUrl, dto.ImageContain, dto.ImageFocus);
        post.Content = content;

        // İngilizce sürüm isteğe bağlı: boş bırakılan alanda sitede Türkçesi görünür
        post.TitleEn = Optional(dto.TitleEn, 200);
        post.SummaryEn = Optional(dto.SummaryEn, 500);
        var contentEn = BlogContentSanitizer.Sanitize(dto.ContentEn ?? "");
        var plainEn = WebUtility.HtmlDecode(TagPattern().Replace(contentEn, "")).Trim();
        post.ContentEn = plainEn.Length == 0 && !contentEn.Contains("<img", StringComparison.OrdinalIgnoreCase) ? null : contentEn;

        return null;
    }
}
