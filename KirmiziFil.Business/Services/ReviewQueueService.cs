using System.Globalization;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class ReviewQueueService : IReviewQueueService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly IBlogPostRepository _posts;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly IShareDraftRepository _drafts;
    private readonly IBlogAdminService _blogAdmin;
    private readonly IWorkshopAdminService _workshopAdmin;
    private readonly IEventAdminService _eventAdmin;
    private readonly UserManager<AppUser> _users;
    private readonly IReviewNotifier _reviews;

    public ReviewQueueService(
        IBlogPostRepository posts,
        IWorkshopRepository workshops,
        IEventRepository events,
        IShareDraftRepository drafts,
        IBlogAdminService blogAdmin,
        IWorkshopAdminService workshopAdmin,
        IEventAdminService eventAdmin,
        UserManager<AppUser> users,
        IReviewNotifier reviews)
    {
        _reviews = reviews;
        _posts = posts;
        _workshops = workshops;
        _events = events;
        _drafts = drafts;
        _blogAdmin = blogAdmin;
        _workshopAdmin = workshopAdmin;
        _eventAdmin = eventAdmin;
        _users = users;
    }

    public async Task<IReadOnlyList<ReviewQueueItemDto>> GetPendingAsync()
    {
        var names = await _users.Users.ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        string? NameOf(int? id) => id is int value ? names.GetValueOrDefault(value) : null;

        var items = new List<ReviewQueueItemDto>();

        items.AddRange((await _posts.GetAllForAdminAsync())
            .Where(p => !p.IsPublished && p.ReviewStatus == ContentReviewStatus.PendingReview)
            .Select(p => Item(ShareTarget.Blog, p.Id, p.Title, p.ImageUrl, NameOf(p.CreatedByUserId), p.SubmittedAt)));

        items.AddRange((await _workshops.GetAllForAdminAsync())
            .Where(w => !w.IsPublished && w.ReviewStatus == ContentReviewStatus.PendingReview)
            .Select(w =>
            {
                var item = Item(ShareTarget.Workshop, w.Id, w.Title, w.ImageUrl, NameOf(w.CreatedByUserId), w.SubmittedAt);
                item.IsCourse = w.Kind == WorkshopKind.Course;
                return item;
            }));

        items.AddRange((await _events.GetAllForAdminAsync())
            .Where(e => !e.IsPublished && e.ReviewStatus == ContentReviewStatus.PendingReview)
            .Select(e => Item(ShareTarget.Event, e.Id, e.Title, e.ImageUrl, NameOf(e.CreatedByUserId), e.SubmittedAt)));

        foreach (var draft in await _drafts.GetPendingAsync())
        {
            var title = await TitleOfAsync(draft.Target, draft.ItemId);

            if (title is null)
            {
                continue; // içerik silinmiş
            }

            var item = Item(draft.Target, draft.ItemId, title.Value.Title, title.Value.ImageUrl,
                NameOf(draft.SubmittedByUserId), draft.SubmittedAt);
            item.IsShare = true;
            item.IsCourse = title.Value.IsCourse;
            items.Add(item);
        }

        return items.OrderBy(i => i.SubmittedAt ?? DateTime.MaxValue).ToList();
    }

    public async Task<int> CountPendingAsync()
    {
        return await _posts.CountPendingReviewAsync()
               + await _workshops.CountPendingReviewAsync()
               + await _events.CountPendingReviewAsync()
               + await _drafts.CountPendingAsync();
    }

    public async Task<ReviewPreviewDto?> GetPreviewAsync(ShareTarget target, int id)
    {
        ReviewPreviewDto? preview = target switch
        {
            ShareTarget.Blog => await BlogPreviewAsync(id),
            ShareTarget.Workshop => await WorkshopPreviewAsync(id),
            _ => await EventPreviewAsync(id)
        };

        if (preview is null)
        {
            return null;
        }

        var draft = await _drafts.GetAsync(target, id);
        preview.SharePending = draft?.Status == ShareDraftStatus.PendingReview;
        return preview;
    }

    public async Task<OperationResultDto> ApproveAsync(ShareTarget target, int id, ContentActorDto actor)
    {
        var item = await LoadAsync(target, id);

        if (item is null)
        {
            return OperationResultDto.Fail("İçerik bulunamadı.");
        }

        if (item.IsPublished)
        {
            return OperationResultDto.Ok("Zaten yayında.");
        }

        var wasPending = item.ReviewStatus == ContentReviewStatus.PendingReview;
        var error = ReviewWorkflow.Apply(item, ContentSaveAction.Publish, null, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        string message = "Onaylandı ve yayına girdi.";

        if (item is BlogPost post)
        {
            post.PublishedAt ??= DateTime.Now;

            if (post.PublishedAt > DateTime.Now)
            {
                message = $"Onaylandı; {post.PublishedAt.Value.ToString("d MMMM HH:mm", Turkish)} tarihinde yayına girecek.";
            }
        }

        await SaveAsync(target);
        await _reviews.AfterContentSaveAsync(target, id, TitleOf(item), item.CreatedByUserId,
            ContentSaveAction.Publish, null, actor, wasPending, IsCourse(item));
        return OperationResultDto.Ok(message);
    }

    public async Task<OperationResultDto> RequestChangesAsync(ShareTarget target, int id, string? note, ContentActorDto actor)
    {
        var item = await LoadAsync(target, id);

        if (item is null)
        {
            return OperationResultDto.Fail("İçerik bulunamadı.");
        }

        var wasPending = !item.IsPublished && item.ReviewStatus == ContentReviewStatus.PendingReview;
        var error = ReviewWorkflow.Apply(item, ContentSaveAction.RequestChanges, note, actor);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        await SaveAsync(target);
        await _reviews.AfterContentSaveAsync(target, id, TitleOf(item), item.CreatedByUserId,
            ContentSaveAction.RequestChanges, note, actor, wasPending, IsCourse(item));
        return OperationResultDto.Ok("Düzeltme isteği editöre iletildi.");
    }

    public async Task<OperationResultDto> DeleteAsync(ShareTarget target, int id, ContentActorDto actor)
    {
        var result = target switch
        {
            ShareTarget.Blog => await _blogAdmin.DeleteAsync(id, actor),
            ShareTarget.Workshop => await _workshopAdmin.DeleteAsync(id, actor),
            _ => await _eventAdmin.DeleteAsync(id, actor)
        };

        if (result.Succeeded)
        {
            var draft = await _drafts.GetAsync(target, id);

            if (draft is not null)
            {
                await _drafts.DeleteAsync(draft);
            }
        }

        return result;
    }

    // ---------------- Yardımcılar ----------------

    private static ReviewQueueItemDto Item(ShareTarget target, int id, string title, string? image, string? by, DateTime? at) => new()
    {
        Target = target,
        Id = id,
        Title = title,
        ImageUrl = image,
        SubmittedBy = by,
        SubmittedAt = at
    };

    private async Task<(string Title, string? ImageUrl, bool IsCourse)?> TitleOfAsync(ShareTarget target, int id)
    {
        switch (target)
        {
            case ShareTarget.Blog:
                var p = await _posts.GetByIdAsync(id);
                return p is null ? null : (p.Title, p.ImageUrl, false);
            case ShareTarget.Workshop:
                var w = await _workshops.GetByIdAsync(id);
                return w is null ? null : (w.Title, w.ImageUrl, w.Kind == WorkshopKind.Course);
            default:
                var e = await _events.GetByIdAsync(id);
                return e is null ? null : (e.Title, e.ImageUrl, false);
        }
    }

    private async Task<IReviewable?> LoadAsync(ShareTarget target, int id) => target switch
    {
        ShareTarget.Blog => await _posts.GetByIdAsync(id),
        ShareTarget.Workshop => await _workshops.GetByIdAsync(id),
        _ => await _events.GetByIdAsync(id)
    };

    private static bool IsCourse(IReviewable item) => item is Workshop { Kind: WorkshopKind.Course };

    private static string TitleOf(IReviewable item) => item switch
    {
        BlogPost p => p.Title,
        Workshop w => w.Title,
        Event e => e.Title,
        _ => ""
    };

    private Task SaveAsync(ShareTarget target) => target switch
    {
        ShareTarget.Blog => _posts.SaveAsync(),
        ShareTarget.Workshop => _workshops.SaveAsync(),
        _ => _events.SaveAsync()
    };

    private async Task<string?> NameAsync(int? userId)
    {
        return userId is int id ? (await _users.FindByIdAsync(id.ToString()))?.DisplayName : null;
    }

    private static ContentState StateOf(IReviewable item) => ReviewWorkflow.StateOf(item);

    private static List<string> Paragraphs(string? text) =>
        (text ?? "").Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .ToList();

    private static string Money(decimal price) => price <= 0 ? "Ücretsiz" : MoneyFormat.Tl(price);

    private async Task<ReviewPreviewDto?> BlogPreviewAsync(int id)
    {
        var p = await _posts.GetByIdAsync(id);

        if (p is null)
        {
            return null;
        }

        var facts = new List<ReviewFact>
        {
            new("Kategori", p.Category),
            new("Yazar", p.Author)
        };

        if (p.PublishedAt is DateTime at)
        {
            facts.Add(new(at > DateTime.Now ? "Yayın tarihi (ileri)" : "Yayın tarihi", at.ToString("d MMMM yyyy HH:mm", Turkish)));
        }

        return new ReviewPreviewDto
        {
            Target = ShareTarget.Blog,
            Id = p.Id,
            Title = p.Title,
            Label = "Blog yazısı",
            Summary = p.Summary,
            ImageUrl = p.ImageUrl,
            ImageContain = p.ImageContain,
            ImageFocus = p.ImageFocus,
            Facts = facts,
            BodyHtml = BlogContentSanitizer.Sanitize(p.Content),
            State = StateOf(p),
            ReviewNote = p.ReviewNote,
            CreatedBy = await NameAsync(p.CreatedByUserId),
            SubmittedAt = p.SubmittedAt
        };
    }

    private async Task<ReviewPreviewDto?> WorkshopPreviewAsync(int id)
    {
        var w = await _workshops.GetByIdAsync(id);

        if (w is null)
        {
            return null;
        }

        var facts = new List<ReviewFact>();
        var isCourse = w.Kind == WorkshopKind.Course;
        var lessonNo = 0;

        foreach (var s in w.Sessions.OrderBy(s => s.StartDate))
        {
            var when = $"{s.StartDate.ToString("d MMMM yyyy dddd, HH:mm", Turkish)}–{s.EndDate.ToString("HH:mm", Turkish)}";
            lessonNo++;

            facts.Add(isCourse
                ? new($"{lessonNo}. ders", string.IsNullOrWhiteSpace(s.Topic) ? when : $"{when} · {s.Topic}")
                : new(w.Sessions.Count > 1 ? "Buluşma" : "Tarih", when));
        }

        if (isCourse)
        {
            facts.Add(new("Seviye", CourseLevels.Name(w.Level ?? CourseLevel.AllLevels)));
            if (!string.IsNullOrWhiteSpace(w.AgeGroup)) facts.Add(new("Yaş grubu", w.AgeGroup));
            if (!string.IsNullOrWhiteSpace(w.Prerequisites)) facts.Add(new("Önkoşul", w.Prerequisites));
        }

        if (!string.IsNullOrWhiteSpace(w.Instructor)) facts.Add(new(isCourse ? "Eğitmen" : "Yürüten", w.Instructor));
        if (!string.IsNullOrWhiteSpace(w.Location)) facts.Add(new("Yer", w.Location));
        facts.Add(new("Ücret", Money(w.Price)));

        if (ActivityKinds.InstallmentText(w.Price, w.InstallmentCount) is string installments)
        {
            facts.Add(new("Taksit", installments));
        }

        if (isCourse && !string.IsNullOrWhiteSpace(w.PricingNote)) facts.Add(new("Ücret notu", w.PricingNote));
        facts.Add(new("Kontenjan", w.Capacity is null ? "Sınırsız" : $"{w.Capacity} kişi"));

        if (w.MinParticipants is int min)
        {
            facts.Add(new("Asgari katılımcı", $"{min} kişi · karar {w.DecisionHoursBefore} saat önce"));
        }

        return new ReviewPreviewDto
        {
            Target = ShareTarget.Workshop,
            IsCourse = isCourse,
            Id = w.Id,
            Title = w.Title,
            Label = isCourse ? "Kurs" : "Atölye",
            Summary = w.Summary,
            ImageUrl = w.ImageUrl,
            ImageContain = w.ImageContain,
            ImageFocus = w.ImageFocus,
            Facts = facts,
            BodyParagraphs = Paragraphs(w.Description),
            State = StateOf(w),
            ReviewNote = w.ReviewNote,
            CreatedBy = await NameAsync(w.CreatedByUserId),
            SubmittedAt = w.SubmittedAt
        };
    }

    private async Task<ReviewPreviewDto?> EventPreviewAsync(int id)
    {
        var e = await _events.GetByIdAsync(id);

        if (e is null)
        {
            return null;
        }

        var date = e.StartDate.ToString("d MMMM yyyy dddd, HH:mm", Turkish);

        if (e.EndDate is DateTime end)
        {
            date += end.Date == e.StartDate.Date
                ? "–" + end.ToString("HH:mm", Turkish)
                : " – " + end.ToString("d MMMM HH:mm", Turkish);
        }

        var facts = new List<ReviewFact> { new("Tarih", date) };

        if (!string.IsNullOrWhiteSpace(e.Category)) facts.Add(new("Kategori", e.Category));
        if (!string.IsNullOrWhiteSpace(e.Location)) facts.Add(new("Yer", e.Location));
        facts.Add(new("Ücret", Money(e.Price)));

        if (ActivityKinds.InstallmentText(e.Price, e.InstallmentCount) is string eventInstallments)
        {
            facts.Add(new("Taksit", eventInstallments));
        }
        facts.Add(new("Katılım", e.Participation switch
        {
            ParticipationType.None => "Kayıt gerekmez",
            ParticipationType.Rsvp => "Katılım bildirimi (sınırsız)",
            _ => e.Capacity is null ? "Kayıtlı · sınırsız" : $"Kayıtlı · {e.Capacity} kişi"
        }));

        if (e.MinParticipants is int min)
        {
            facts.Add(new("Asgari katılımcı", $"{min} kişi · karar {e.DecisionHoursBefore} saat önce"));
        }

        return new ReviewPreviewDto
        {
            Target = ShareTarget.Event,
            Id = e.Id,
            Title = e.Title,
            Label = "Etkinlik",
            Summary = e.Summary,
            ImageUrl = e.ImageUrl,
            ImageContain = e.ImageContain,
            ImageFocus = e.ImageFocus,
            Facts = facts,
            BodyParagraphs = Paragraphs(e.Description),
            State = StateOf(e),
            ReviewNote = e.ReviewNote,
            CreatedBy = await NameAsync(e.CreatedByUserId),
            SubmittedAt = e.SubmittedAt
        };
    }
}
