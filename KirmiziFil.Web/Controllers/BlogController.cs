using KirmiziFil.Web.Localization;
using System.Globalization;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Services;
using KirmiziFil.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Controllers;

[Route("blog")]
public class BlogController : Controller
{
    private const int PageSize = 9;
    private const int RelatedCount = 3;
    private const string NewsletterMessageKey = "NewsletterMessage";
    private const string NewsletterErrorKey = "NewsletterError";

    private static CultureInfo Turkish => SiteCulture.Dates;

    private const string WriteSuccessKey = "BlogWriteSent";
    private const string WriteFragment = "yaz";

    private readonly IBlogService _blogService;
    private readonly INewsletterService _newsletterService;
    private readonly ISiteContentService _siteContent;
    private readonly IBlogSubmissionService _submissions;
    private readonly ImageStorage _images;

    public BlogController(
        IBlogService blogService,
        INewsletterService newsletterService,
        ISiteContentService siteContent,
        IBlogSubmissionService submissions,
        ImageStorage images)
    {
        _blogService = blogService;
        _newsletterService = newsletterService;
        _siteContent = siteContent;
        _submissions = submissions;
        _images = images;
    }

    /// <summary>Ziyaretçi blog yazısı gönderir; editör düzenler, yönetici onaylayınca gönderenin adıyla yayınlanır.</summary>
    [HttpGet("yaz")]
    public async Task<IActionResult> Write()
    {
        var vm = await BuildWriteAsync(new BlogWriteFormModel());
        vm.SubmitSucceeded = TempData[WriteSuccessKey] is true;
        return View(vm);
    }

    [HttpPost("yaz")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ImageStorage.MaxBytes + 512 * 1024)]
    public async Task<IActionResult> Write([Bind(Prefix = "Form")] BlogWriteFormModel form, IFormFile? photo)
    {
        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[WriteSuccessKey] = true;
            return Redirect("/blog/yaz#" + WriteFragment);
        }

        string? photoPath = null;

        if (ModelState.IsValid && photo is { Length: > 0 })
        {
            var (path, error) = await _images.SavePrivateAsync(photo, "blog-gonderi");

            if (error is not null)
            {
                ModelState.AddModelError("photo", SiteCulture.T(error));
            }

            photoPath = path;
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildWriteAsync(form));
        }

        var language = SiteCulture.IsEnglish ? KirmiziFil.Entities.RegistrationLanguages.English : null;
        await _submissions.CreateAsync(form.ToDto(photoPath, language));

        TempData[WriteSuccessKey] = true;
        return Redirect("/blog/yaz#" + WriteFragment);
    }

    private async Task<BlogWritePageViewModel> BuildWriteAsync(BlogWriteFormModel form)
    {
        var texts = await _siteContent.GetTextsAsync();

        return new BlogWritePageViewModel
        {
            Hero = new PageHeroViewModel
            {
                Eyebrow = SiteCulture.T("Blog"),
                Title = texts["blog.write.title"],
                Description = texts["blog.write.description"],
                Color = "blue",
                PrimaryButtonText = SiteCulture.T("Hemen Yaz"),
                PrimaryButtonUrl = "#" + WriteFragment,
                SecondaryButtonText = SiteCulture.T("Yazıları Oku"),
                SecondaryButtonUrl = "/blog"
            },
            Form = form
        };
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, string? kategori, string? ay, int sayfa = 1)
    {
        var (year, month) = ParseMonth(ay);
        var monthValue = year is null ? null : ay;

        var result = await _blogService.SearchAsync(new BlogSearchRequestDto
        {
            Search = q,
            Category = kategori,
            Year = year,
            Month = month,
            Page = sayfa,
            PageSize = PageSize
        });

        var categories = await _blogService.GetCategoriesAsync();
        var archive = await _blogService.GetArchiveAsync();
        var texts = await _siteContent.GetTextsAsync();

        var vm = new BlogIndexViewModel
        {
            Hero = new PageHeroViewModel
            {
                Title = texts["blog.hero.title"],
                Description = texts["blog.hero.description"],
                Color = "blue",
                PrimaryButtonText = SiteCulture.T("Yazı Gönder"),
                PrimaryButtonUrl = "/blog/yaz"
            },

            Search = q,
            SelectedCategory = kategori,
            SelectedMonth = monthValue,

            Categories = new[] { new BlogFilterLink
                {
                    Label = "Tümü",
                    Url = BuildUrl(q, null, monthValue, 1),
                    IsActive = string.IsNullOrEmpty(kategori)
                } }
                .Concat(categories.Select(c => new BlogFilterLink
                {
                    Label = c,
                    Url = BuildUrl(q, c, monthValue, 1),
                    IsActive = c == kategori
                }))
                .ToList(),

            ArchiveMonths = archive
                .Select(m => new BlogArchiveOption
                {
                    Value = $"{m.Year:D4}-{m.Month:D2}",
                    Label = $"{new DateTime(m.Year, m.Month, 1).ToString("MMMM yyyy", Turkish)} ({m.Count})"
                })
                .ToList(),

            Posts = result.Items.Select(BlogPostItem.FromDto).ToList(),
            TotalCount = result.TotalCount,
            IsFiltered = !string.IsNullOrWhiteSpace(q) || !string.IsNullOrEmpty(kategori) || monthValue is not null,
            ClearFiltersUrl = BuildUrl(null, null, null, 1),

            Pages = Enumerable.Range(1, result.TotalPages)
                .Select(n => new PageLink
                {
                    Number = n,
                    Url = BuildUrl(q, kategori, monthValue, n),
                    IsCurrent = n == result.Page
                })
                .ToList(),
            PreviousPageUrl = result.Page > 1 ? BuildUrl(q, kategori, monthValue, result.Page - 1) : null,
            NextPageUrl = result.Page < result.TotalPages ? BuildUrl(q, kategori, monthValue, result.Page + 1) : null,

            Newsletter = BuildNewsletterBox(Url.Action(nameof(Index))!)
        };

        return View(vm);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug)
    {
        var post = await _blogService.GetBySlugAsync(slug);

        if (post is null)
        {
            return NotFound();
        }

        var related = await _blogService.GetRelatedAsync(post, RelatedCount);

        var vm = new BlogDetailViewModel
        {
            Post = BlogArticle.FromDto(post),
            Related = related.Select(BlogPostItem.FromDto).ToList(),
            Newsletter = BuildNewsletterBox($"/blog/{post.Slug}")
        };

        return View(vm);
    }

    [HttpPost("bulten")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subscribe([Bind(Prefix = "Form")] NewsletterFormModel form, string? returnUrl)
    {
        var target = (Url.IsLocalUrl(returnUrl) ? returnUrl : "/") + "#bulten";

        // Gizli alan doluysa büyük olasılıkla bot: kaydetmeden başarılı gibi davran.
        if (!string.IsNullOrEmpty(form.Website))
        {
            TempData[NewsletterMessageKey] = SiteCulture.T("Teşekkürler, bültene kaydoldun!");
            return LocalRedirect(target);
        }

        if (!ModelState.IsValid)
        {
            TempData[NewsletterMessageKey] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? SiteCulture.T("Lütfen bilgileri kontrol et.");
            TempData[NewsletterErrorKey] = true;
            return LocalRedirect(target);
        }

        var result = await _newsletterService.SubscribeAsync(form.Email, "blog");

        TempData[NewsletterMessageKey] = result == NewsletterResult.Subscribed
            ? SiteCulture.T("Teşekkürler, bültene kaydoldun! Yeni yazılar ve etkinlikler e-postana gelecek.")
            : SiteCulture.T("Bu e-posta adresi zaten bültenimize kayıtlı.");

        return LocalRedirect(target);
    }

    private NewsletterBoxViewModel BuildNewsletterBox(string returnUrl)
    {
        return new NewsletterBoxViewModel
        {
            ReturnUrl = returnUrl,
            Message = TempData[NewsletterMessageKey] as string,
            IsError = TempData[NewsletterErrorKey] is true
        };
    }

    private string BuildUrl(string? q, string? kategori, string? ay, int sayfa)
    {
        var url = Url.Action(nameof(Index), new
        {
            q = string.IsNullOrWhiteSpace(q) ? null : q,
            kategori = string.IsNullOrEmpty(kategori) ? null : kategori,
            ay,
            sayfa = sayfa > 1 ? sayfa : (int?)null
        });

        return url + "#yazilar";
    }

    /// <summary>"2026-12" → (2026, 12); geçersizse (null, null)</summary>
    private static (int? Year, int? Month) ParseMonth(string? value)
    {
        if (DateTime.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return (date.Year, date.Month);
        }

        return (null, null);
    }
}
