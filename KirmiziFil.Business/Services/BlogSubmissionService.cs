using System.Net;
using System.Text;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Ziyaretçilerin sitedeki formdan gönderdiği blog yazıları.</summary>
public interface IBlogSubmissionService
{
    Task<int> CreateAsync(BlogSubmissionCreateDto dto);

    /// <summary>status null: reddedilenler hariç hepsi.</summary>
    Task<IReadOnlyList<BlogSubmissionDto>> GetAllAsync(BlogSubmissionStatus? status);

    /// <summary>Panelde açar; "Yeni" ise "Okundu" yapar.</summary>
    Task<BlogSubmissionDto?> OpenAsync(int id);

    Task<BlogSubmissionDto?> GetAsync(int id);

    Task<IReadOnlyDictionary<BlogSubmissionStatus, int>> CountByStatusAsync();

    /// <summary>
    /// Yazıyı gönderenin adıyla blog taslağına çevirir. imageUrl: herkese açık klasöre kopyalanmış fotoğraf (yoksa null).
    /// Başarılıysa Id oluşan blog yazısıdır.
    /// </summary>
    Task<OperationResultDto> ConvertAsync(int id, string? imageUrl, ContentActorDto actor);

    /// <summary>"Yayınlanmayacak" ya da geri "Okundu"; panel notu.</summary>
    Task<OperationResultDto> UpdateAsync(int id, BlogSubmissionStatus status, string? adminNote);

    /// <summary>Kaydı siler (KVKK). Silinen fotoğrafın yolunu döner.</summary>
    Task<(OperationResultDto Result, string? PhotoPath)> DeleteAsync(int id);
}

public class BlogSubmissionService : IBlogSubmissionService
{
    public const string Category = "Topluluktan";

    private readonly IBlogSubmissionRepository _repository;
    private readonly IBlogPostRepository _posts;
    private readonly IBlogAdminService _blogAdmin;
    private readonly INotificationCenter _center;
    private readonly INotificationService _emails;

    public BlogSubmissionService(
        IBlogSubmissionRepository repository,
        IBlogPostRepository posts,
        IBlogAdminService blogAdmin,
        INotificationCenter center,
        INotificationService emails)
    {
        _repository = repository;
        _posts = posts;
        _blogAdmin = blogAdmin;
        _center = center;
        _emails = emails;
    }

    public async Task<int> CreateAsync(BlogSubmissionCreateDto dto)
    {
        var submission = new BlogSubmission
        {
            Name = dto.Name.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            Title = dto.Title.Trim(),
            Text = Normalize(dto.Text),
            PhotoPath = dto.PhotoPath,
            Language = dto.Language == RegistrationLanguages.English ? RegistrationLanguages.English : null,
            ConsentGivenAt = DateTime.Now
        };

        await _repository.AddAsync(submission);
        await _center.NotifyAsync(NotificationRequests.NewBlogSubmission(submission.Id, submission.Name, submission.Title));
        await _emails.BlogSubmissionReceivedAsync(submission.Email, submission.Name, submission.Title,
            submission.Language == RegistrationLanguages.English);

        return submission.Id;
    }

    public async Task<IReadOnlyList<BlogSubmissionDto>> GetAllAsync(BlogSubmissionStatus? status)
    {
        return (await _repository.GetAllAsync(status)).Select(ToDto).ToList();
    }

    public async Task<BlogSubmissionDto?> OpenAsync(int id)
    {
        var submission = await _repository.GetByIdAsync(id);

        if (submission is null)
        {
            return null;
        }

        if (submission.Status == BlogSubmissionStatus.New)
        {
            submission.Status = BlogSubmissionStatus.Read;
            await _repository.SaveAsync(submission);
        }

        return ToDto(submission);
    }

    public async Task<BlogSubmissionDto?> GetAsync(int id)
    {
        var submission = await _repository.GetByIdAsync(id);
        return submission is null ? null : ToDto(submission);
    }

    public async Task<IReadOnlyDictionary<BlogSubmissionStatus, int>> CountByStatusAsync()
    {
        return await _repository.CountByStatusAsync();
    }

    public async Task<OperationResultDto> ConvertAsync(int id, string? imageUrl, ContentActorDto actor)
    {
        var submission = await _repository.GetByIdAsync(id);

        if (submission is null)
        {
            return OperationResultDto.Fail("Yazı bulunamadı.");
        }

        // Taslak silinmişse yeniden çevrilebilir
        if (submission.BlogPostId is { } existing && await _posts.GetByIdAsync(existing) is not null)
        {
            return OperationResultDto.Fail("Bu yazı zaten blog taslağına çevrildi.");
        }

        var result = await _blogAdmin.CreateAsync(new BlogPostEditDto
        {
            Title = submission.Title,
            Summary = Summary(submission.Text),
            Category = Category,
            Author = submission.Name,
            ImageUrl = imageUrl,
            Content = ToHtml(submission.Text)
        }, ContentSaveAction.SaveDraft, actor);

        if (!result.Succeeded)
        {
            return result;
        }

        submission.BlogPostId = result.Id;
        submission.Status = BlogSubmissionStatus.Converted;
        await _repository.SaveAsync(submission);
        return result;
    }

    public async Task<OperationResultDto> UpdateAsync(int id, BlogSubmissionStatus status, string? adminNote)
    {
        var submission = await _repository.GetByIdAsync(id);

        if (submission is null)
        {
            return OperationResultDto.Fail("Yazı bulunamadı.");
        }

        if (status is not (BlogSubmissionStatus.Read or BlogSubmissionStatus.Rejected))
        {
            return OperationResultDto.Fail("Geçersiz durum.");
        }

        if ((submission.Status is BlogSubmissionStatus.Converted or BlogSubmissionStatus.Published) && status == BlogSubmissionStatus.Rejected)
        {
            return OperationResultDto.Fail("Bu yazı blog taslağına çevrildi; yayınlanmayacaksa önce blogdaki taslağı sil.");
        }

        if (submission.Status is not (BlogSubmissionStatus.Converted or BlogSubmissionStatus.Published))
        {
            submission.Status = status;
        }

        submission.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
        await _repository.SaveAsync(submission);

        return OperationResultDto.Ok(status == BlogSubmissionStatus.Rejected && submission.Status == BlogSubmissionStatus.Rejected
            ? "Yazı “Yayınlanmayacak” olarak işaretlendi."
            : "Kaydedildi.");
    }

    public async Task<(OperationResultDto Result, string? PhotoPath)> DeleteAsync(int id)
    {
        var submission = await _repository.GetByIdAsync(id);

        if (submission is null)
        {
            return (OperationResultDto.Fail("Yazı bulunamadı."), null);
        }

        await _repository.DeleteAsync(submission);
        return (OperationResultDto.Ok("Gönderi ve gönderenin bilgileri silindi. Blogdaki taslak / yazı (varsa) duruyor."), submission.PhotoPath);
    }

    /// <summary>Satır sonlarını düzeltir, 3'ten fazla boş satırı ikiye indirir.</summary>
    private static string Normalize(string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(l => l.TrimEnd());
        var result = new StringBuilder();
        var blank = 0;

        foreach (var line in lines)
        {
            blank = line.Length == 0 ? blank + 1 : 0;

            if (blank <= 1)
            {
                result.Append(line).Append('\n');
            }
        }

        return result.ToString().Trim();
    }

    private static IEnumerable<string> Paragraphs(string text) =>
        text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Düz metni blog editörünün HTML'ine çevirir (paragraf ve satır sonu; başka biçim yok).</summary>
    private static string ToHtml(string text) =>
        string.Concat(Paragraphs(text).Select(p => "<p>" + WebUtility.HtmlEncode(p).Replace("\n", "<br>") + "</p>"));

    /// <summary>Kısa tanıtım: ilk paragrafın en fazla ~200 karakteri, kelime ortasında kesmeden.</summary>
    private static string Summary(string text)
    {
        var first = (Paragraphs(text).FirstOrDefault() ?? "").Replace('\n', ' ');

        if (first.Length <= 200)
        {
            return first;
        }

        var cut = first[..200];
        var space = cut.LastIndexOf(' ');
        return (space > 120 ? cut[..space] : cut).TrimEnd(',', ';', ':', '-', ' ') + "…";
    }

    private static BlogSubmissionDto ToDto(BlogSubmission s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Email = s.Email,
        Title = s.Title,
        Text = s.Text,
        PhotoPath = s.PhotoPath,
        Language = s.Language,
        Status = s.Status,
        BlogPostId = s.BlogPostId,
        AdminNote = s.AdminNote,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt,
        PublishedNoticeSentAt = s.PublishedNoticeSentAt
    };
}

/// <summary>
/// Ziyaretçiden gelen yazı yayınlandığında gönderene bir kez "Yazın yayında" e-postası gönderir.
/// BlogAdminService kaydettikten sonra çağırır (BlogSubmissionService'e bağımlı olmadan, döngü olmasın diye ayrı).
/// </summary>
public interface IBlogSubmissionPublishNotifier
{
    Task AfterPostSavedAsync(BlogPost post);
}

public class BlogSubmissionPublishNotifier : IBlogSubmissionPublishNotifier
{
    private readonly IBlogSubmissionRepository _repository;
    private readonly INotificationService _emails;

    public BlogSubmissionPublishNotifier(IBlogSubmissionRepository repository, INotificationService emails)
    {
        _repository = repository;
        _emails = emails;
    }

    public async Task AfterPostSavedAsync(BlogPost post)
    {
        if (!post.IsPublished)
        {
            return;
        }

        var submission = await _repository.GetByBlogPostIdAsync(post.Id);

        if (submission is null || submission.PublishedNoticeSentAt is not null)
        {
            return;
        }

        var english = submission.Language == RegistrationLanguages.English;
        var title = english && !string.IsNullOrWhiteSpace(post.TitleEn) ? post.TitleEn! : post.Title;

        await _emails.BlogSubmissionPublishedAsync(submission.Email, submission.Name, title,
            "/blog/" + post.Slug, post.PublishedAt ?? DateTime.Now, english);

        submission.Status = BlogSubmissionStatus.Published;
        submission.PublishedNoticeSentAt = DateTime.Now;
        await _repository.SaveAsync(submission);
    }
}
