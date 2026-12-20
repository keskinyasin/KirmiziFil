using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using KirmiziFil.Business.Content;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;

namespace KirmiziFil.Business.Services;

public class ShareKitService : IShareKitService
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly CultureInfo English = new("en-GB");
    private static readonly string[] Colors = ["red", "green", "yellow", "blue"];

    /// <summary>X bağlantıları uzunluğundan bağımsız 23 karakter sayar.</summary>
    private const int XLinkLength = 23;
    private const int XLimit = 280;

    private static readonly Dictionary<string, string> BlogColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Repair"] = "red",
        ["Tamir"] = "red",
        ["Atölye"] = "yellow",
        ["Vegan Food"] = "blue",
        ["İkinci El"] = "green",
        ["Workshop"] = "yellow",
        ["Kafe"] = "blue"
    };

    private readonly IBlogPostRepository _posts;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly IShareDraftRepository _drafts;
    private readonly UserManager<AppUser> _users;
    private readonly IReviewNotifier _reviews;
    private readonly ISiteContentService _siteContent;

    public ShareKitService(
        IBlogPostRepository posts,
        IWorkshopRepository workshops,
        IEventRepository events,
        IShareDraftRepository drafts,
        UserManager<AppUser> users,
        IReviewNotifier reviews,
        ISiteContentService siteContent)
    {
        _reviews = reviews;
        _siteContent = siteContent;
        _posts = posts;
        _workshops = workshops;
        _events = events;
        _drafts = drafts;
        _users = users;
    }

    public async Task<ShareKitDto?> GetAsync(ShareTarget target, int id, string baseUrl, bool english = false)
    {
        var kit = await BuildAutoAsync(target, id, baseUrl, english);

        if (kit is null)
        {
            return null;
        }

        var draft = await _drafts.GetAsync(target, id);

        if (draft is not null)
        {
            // İngilizcede yazılar otomatik (kaydedilmez); renk, yakınlaştırma ve yerleşim Türkçe taslaktan gelir
            if (english)
            {
                ApplyLook(kit, draft);
            }
            else
            {
                ApplyDraft(kit, draft);
            }

            if (draft.UpdatedByUserId is int userId)
            {
                kit.DraftUpdatedBy = (await _users.FindByIdAsync(userId.ToString()))?.DisplayName;
            }
        }

        return kit;
    }

    public async Task<OperationResultDto> SaveAsync(
        ShareTarget target, int id, ShareKitEditDto dto, ShareSaveAction action, string? reviewNote,
        string baseUrl, ContentActorDto actor)
    {
        var auto = await BuildAutoAsync(target, id, baseUrl);

        if (auto is null)
        {
            return OperationResultDto.Fail("İçerik bulunamadı.");
        }

        var draft = await _drafts.GetAsync(target, id);

        // Yönetici için "kaydet", "onaya gönder" ve "onayla" aynıdır: kaydeder ve onaylar.
        if (actor.IsAdmin && action is ShareSaveAction.Save or ShareSaveAction.SubmitForReview)
        {
            action = ShareSaveAction.Approve;
        }

        switch (action)
        {
            case ShareSaveAction.Reset:
                if (draft is not null)
                {
                    await _drafts.DeleteAsync(draft);
                }

                return OperationResultDto.Ok("Otomatik yazılara dönüldü.");

            case ShareSaveAction.RequestChanges:
                if (!actor.IsAdmin)
                {
                    return OperationResultDto.Fail("Bu işlemi yalnızca yöneticiler yapabilir.");
                }

                if (draft is null)
                {
                    return OperationResultDto.Fail("Düzeltme istenecek bir paylaşım taslağı yok.");
                }

                if (string.IsNullOrWhiteSpace(reviewNote))
                {
                    return OperationResultDto.Fail("Düzeltme isterken editöre ne yapması gerektiğini bir notla yaz.");
                }

                if (reviewNote.Length > 1000)
                {
                    return OperationResultDto.Fail("Not en fazla 1000 karakter olabilir.");
                }

                var editor = draft.SubmittedByUserId ?? draft.UpdatedByUserId;
                draft.Status = ShareDraftStatus.ChangesRequested;
                draft.ReviewNote = reviewNote.Trim();
                await _drafts.SaveAsync();
                await _reviews.ShareDecidedAsync(target, id, auto.Title, editor, actor.UserId, approved: false, draft.ReviewNote, auto.IsCourse);
                return OperationResultDto.Ok("Düzeltme isteği editöre iletildi.");

            case ShareSaveAction.Approve when !actor.IsAdmin:
                return OperationResultDto.Fail("Yalnızca yöneticiler onaylayabilir; onaya gönder.");
        }

        var error = Validate(dto);

        if (error is not null)
        {
            return OperationResultDto.Fail(error);
        }

        var isNew = draft is null;
        var wasPendingBy = draft?.Status == ShareDraftStatus.PendingReview ? draft.SubmittedByUserId : null;
        draft ??= new ShareDraft { Target = target, ItemId = id };
        var hasChanges = ApplyEdits(draft, dto, auto);

        if (!hasChanges)
        {
            // Her şey otomatikle aynı: taslağa gerek yok, onay da gerekmez.
            if (!isNew)
            {
                await _drafts.DeleteAsync(draft);
            }

            return OperationResultDto.Ok("Değişiklik yok; otomatik yazılar kullanılıyor, onay gerekmez.");
        }

        draft.UpdatedByUserId = actor.UserId;
        draft.UpdatedAt = DateTime.Now;
        string message;

        if (action == ShareSaveAction.Approve)
        {
            draft.Status = ShareDraftStatus.Approved;
            draft.ReviewNote = null;
            draft.ApprovedByUserId = actor.UserId;
            draft.ApprovedAt = DateTime.Now;
            message = "Paylaşım kaydedildi ve onaylandı.";
        }
        else if (action == ShareSaveAction.SubmitForReview)
        {
            draft.Status = ShareDraftStatus.PendingReview;
            draft.ReviewNote = null;
            draft.SubmittedByUserId = actor.UserId;
            draft.SubmittedAt = DateTime.Now;
            message = "Paylaşım onaya gönderildi. Yönetici onaylayınca indirme ve paylaşım açılır.";
        }
        else
        {
            // Düzeltme istenmişse not görünür kalsın; onaylıysa değişiklik yeniden onay ister.
            if (draft.Status != ShareDraftStatus.ChangesRequested)
            {
                draft.Status = ShareDraftStatus.Draft;
            }

            message = "Taslak kaydedildi. Hazır olunca onaya gönder.";
        }

        if (isNew)
        {
            await _drafts.AddAsync(draft);
        }
        else
        {
            await _drafts.SaveAsync();
        }

        if (action == ShareSaveAction.SubmitForReview)
        {
            await _reviews.ShareSubmittedAsync(target, id, auto.Title, actor.UserId, auto.IsCourse);
        }
        else if (action == ShareSaveAction.Approve)
        {
            await _reviews.ShareDecidedAsync(target, id, auto.Title, wasPendingBy, actor.UserId, approved: true, null, auto.IsCourse);
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Taslak ----------------

    private static void ApplyDraft(ShareKitDto kit, ShareDraft draft)
    {
        kit.ImageLabel = draft.ImageLabel ?? kit.ImageLabel;
        kit.ImageTitle = draft.ImageTitle ?? kit.ImageTitle;
        kit.ImageDateLine = draft.ImageDateLine ?? kit.ImageDateLine;
        kit.ImageLocation = draft.ImageLocation ?? kit.ImageLocation;
        kit.ImageExtras = draft.ImageExtras ?? kit.ImageExtras;
        kit.ImageSummary = draft.ImageSummary ?? kit.ImageSummary;
        kit.InstagramCaption = draft.InstagramCaption ?? kit.InstagramCaption;
        kit.FacebookText = draft.FacebookText ?? kit.FacebookText;
        kit.XText = draft.XText ?? kit.XText;
        kit.WhatsAppText = draft.WhatsAppText ?? kit.WhatsAppText;

        ApplyLook(kit, draft);

        kit.HasDraft = true;
        kit.DraftStatus = draft.Status;
        kit.ReviewNote = draft.ReviewNote;
        kit.DraftUpdatedAt = draft.UpdatedAt;
        kit.SubmittedAt = draft.SubmittedAt;
    }

    /// <summary>Taslaktan yalnız görünüm: renk, bölme, yakınlaştırma, odak, başlık boyutu, hizalama.</summary>
    private static void ApplyLook(ShareKitDto kit, ShareDraft draft)
    {
        kit.ImageColor = draft.ImageColor ?? kit.ImageColor;
        kit.PostSplit = draft.PostSplit ?? kit.PostSplit;
        kit.StorySplit = draft.StorySplit;
        kit.ImageZoom = draft.ImageZoom ?? kit.ImageZoom;
        kit.ImageFocusX = draft.ImageFocusX ?? kit.ImageFocusX;
        kit.ImageFocusY = draft.ImageFocusY ?? kit.ImageFocusY;
        kit.TitleScale = draft.TitleScale ?? kit.TitleScale;
        kit.TextAlign = draft.TextAlign ?? kit.TextAlign;
    }

    /// <summary>
    /// Yalnızca otomatikten farklı alanları saklar (boş bırakılan da bir değişikliktir: o satır görünmez).
    /// Böylece içerikte sonradan yapılan değişiklikler dokunulmamış alanlara yansımaya devam eder.
    /// </summary>
    private static bool ApplyEdits(ShareDraft draft, ShareKitEditDto dto, ShareKitDto auto)
    {
        draft.ImageLabel = Diff(dto.ImageLabel, auto.ImageLabel);
        draft.ImageTitle = Diff(dto.ImageTitle, auto.ImageTitle);
        draft.ImageDateLine = Diff(dto.ImageDateLine, auto.ImageDateLine);
        draft.ImageLocation = Diff(dto.ImageLocation, auto.ImageLocation);
        draft.ImageExtras = Diff(dto.ImageExtras, auto.ImageExtras);
        draft.ImageSummary = Diff(dto.ImageSummary, auto.ImageSummary);
        draft.InstagramCaption = Diff(dto.InstagramCaption, auto.InstagramCaption);
        draft.FacebookText = Diff(dto.FacebookText, auto.FacebookText);
        draft.XText = Diff(dto.XText, auto.XText);
        draft.WhatsAppText = Diff(dto.WhatsAppText, auto.WhatsAppText);
        ApplyLayout(draft, dto, auto);

        return new[]
        {
            draft.ImageLabel, draft.ImageTitle, draft.ImageDateLine, draft.ImageLocation, draft.ImageExtras,
            draft.ImageSummary, draft.InstagramCaption, draft.FacebookText, draft.XText, draft.WhatsAppText,
            draft.ImageColor, draft.TextAlign
        }.Any(v => v is not null)
        || new[]
        {
            draft.PostSplit, draft.StorySplit, draft.ImageZoom, draft.ImageFocusX, draft.ImageFocusY, draft.TitleScale
        }.Any(v => v is not null);
    }

    /// <summary>
    /// Görsel düzeni: sınırların dışındaki değerler sınıra çekilir, otomatikle aynı olanlar saklanmaz.
    /// </summary>
    private static void ApplyLayout(ShareDraft draft, ShareKitEditDto dto, ShareKitDto auto)
    {
        var color = dto.ImageColor is string c && ShareLayout.Colors.Contains(c) ? c : null;
        draft.ImageColor = color == auto.ImageColor ? null : color;

        var post = Math.Clamp(dto.PostSplit ?? auto.PostSplit, ShareLayout.MinSplit, ShareLayout.PostHeight - ShareLayout.MinBand);
        draft.PostSplit = post == auto.PostSplit ? null : post;

        int? story = dto.StorySplit is int s
            ? Math.Clamp(s, ShareLayout.MinSplit, ShareLayout.StoryHeight - ShareLayout.MinBand)
            : null;
        draft.StorySplit = story == post ? null : story;

        var zoom = Math.Clamp(dto.ImageZoom ?? 100, 100, 300);
        draft.ImageZoom = zoom == 100 ? null : zoom;

        // Konum iki eksen birlikte saklanır
        var x = Math.Clamp(dto.ImageFocusX ?? auto.ImageFocusX, 0, 100);
        var y = Math.Clamp(dto.ImageFocusY ?? auto.ImageFocusY, 0, 100);
        var moved = x != auto.ImageFocusX || y != auto.ImageFocusY;
        draft.ImageFocusX = moved ? x : null;
        draft.ImageFocusY = moved ? y : null;

        var scale = Math.Clamp(dto.TitleScale ?? 100, 70, 130);
        draft.TitleScale = scale == 100 ? null : scale;

        draft.TextAlign = dto.TextAlign == "center" ? "center" : null;
    }

    /// <summary>Sitede ve paylaşım kitinde aynı renk: türü anlatır.</summary>
    private static string TypeColor(ShareKitDto k)
    {
        if (EventCategories.IsRepair(k.Category))
        {
            return "red";
        }

        return k.Target switch
        {
            ShareTarget.Workshop => k.IsCourse ? "blue" : "yellow",
            ShareTarget.Event => "green",
            _ => "petrol"
        };
    }

    /// <summary>"50% 30%" biçimindeki odak ayarını yüzdelere çevirir.</summary>
    private static (int X, int Y) ParseFocus(string? focus)
    {
        var m = Regex.Match(focus ?? "", @"(-?[\d.]+)%\s+(-?[\d.]+)%");

        if (!m.Success)
        {
            return (50, 50);
        }

        static int Percent(string s) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Clamp((int)Math.Round(v), 0, 100) : 50;

        return (Percent(m.Groups[1].Value), Percent(m.Groups[2].Value));
    }

    private static string? Diff(string? value, string? auto)
    {
        var a = Normalize(value);
        return a == Normalize(auto) ? null : a;
    }

    private static string Normalize(string? value) => (value ?? "").Replace("\r\n", "\n").Trim();

    private static string? Validate(ShareKitEditDto dto)
    {
        (string? Value, int Max, string Name)[] fields =
        [
            (dto.ImageLabel, 100, "Üst satır"),
            (dto.ImageTitle, 200, "Başlık"),
            (dto.ImageDateLine, 150, "Tarih ve saat"),
            (dto.ImageLocation, 150, "Yer"),
            (dto.ImageExtras, 150, "Ücret / kontenjan"),
            (dto.ImageSummary, 500, "Özet"),
            (dto.InstagramCaption, 2200, "Instagram metni"),
            (dto.FacebookText, 3000, "Facebook metni"),
            (dto.XText, 500, "X metni"),
            (dto.WhatsAppText, 1000, "WhatsApp metni")
        ];

        foreach (var (value, max, name) in fields)
        {
            if (Normalize(value).Length > max)
            {
                return $"{name} en fazla {max} karakter olabilir.";
            }
        }

        return string.IsNullOrWhiteSpace(dto.ImageTitle) ? "Görseldeki başlık boş olamaz." : null;
    }

    // ---------------- Otomatik paket ----------------

    private async Task<ShareKitDto?> BuildAutoAsync(ShareTarget target, int id, string baseUrl, bool english = false)
    {
        baseUrl = baseUrl.TrimEnd('/');

        var kit = target switch
        {
            ShareTarget.Blog => await FromBlogAsync(id, baseUrl, english),
            ShareTarget.Workshop => await FromWorkshopAsync(id, baseUrl, english),
            _ => await FromEventAsync(id, baseUrl, english)
        };

        if (kit is null)
        {
            return null;
        }

        var tags = Hashtags(kit);
        kit.InstagramStoryUrl = WithSource(kit, "instagram", "story");
        kit.FacebookUrl = WithSource(kit, "facebook", "social");
        kit.InstagramCaption = InstagramCaption(kit, tags);
        kit.FacebookText = FacebookText(kit, tags);
        kit.XText = XText(kit, tags);
        kit.WhatsAppText = WhatsAppText(kit);

        kit.ImageLabel = kit.Label;
        kit.ImageTitle = kit.DisplayTitle ?? kit.Title;
        // Görselde gün(ler) bir satırda, saat altında
        kit.ImageDateLine = kit.DateLine is null ? null : kit.TimeLine is null ? kit.DateLine : $"{kit.DateLine}\n{kit.TimeLine}";
        // "Kırmızı Fil Atölye - Kavaklıdere Mah. …": yerin adı bir satırda, adres altında
        kit.ImageLocation = LocationLines(kit.Location, kit.IsEnglish);
        kit.ImageExtras = string.Join(" · ", new[] { kit.PriceText, kit.SpotsText }.Where(s => !string.IsNullOrEmpty(s)));
        kit.ImageSummary = kit.Summary;

        kit.ImageColor = TypeColor(kit);
        (kit.ImageFocusX, kit.ImageFocusY) = ParseFocus(kit.ImageFocus);

        return kit;
    }

    // ---------------- Kaynaklar ----------------

    private async Task<ShareKitDto?> FromBlogAsync(int id, string baseUrl, bool en)
    {
        var p = await _posts.GetByIdAsync(id);

        if (p is null)
        {
            return null;
        }

        var hasEnglish = en && !string.IsNullOrWhiteSpace(p.TitleEn);

        return new ShareKitDto
        {
            Target = ShareTarget.Blog,
            IsEnglish = en,
            Id = p.Id,
            Title = hasEnglish ? p.TitleEn! : p.Title,
            DisplayTitle = hasEnglish ? null : p.DisplayTitle,
            Summary = Pick(en, p.SummaryEn, p.Summary),
            Label = en ? "BLOG" : $"BLOG · {p.Category.ToUpper(Turkish)}",
            Category = p.Category,
            ImageUrl = p.ImageUrl,
            ImageContain = p.ImageContain,
            ImageFocus = p.ImageFocus,
            Color = BlogColors.GetValueOrDefault(p.Category, "red"),
            Url = $"{baseUrl}/blog/{p.Slug}",
            IsLive = p.IsPublished && p.PublishedAt <= DateTime.Now
        };
    }

    private async Task<ShareKitDto?> FromWorkshopAsync(int id, string baseUrl, bool en)
    {
        var w = await _workshops.GetByIdAsync(id);

        if (w is null)
        {
            return null;
        }

        var sessions = w.Sessions.OrderBy(s => s.StartDate).ToList();
        var first = sessions.FirstOrDefault();
        var confirmed = (await _workshops.GetConfirmedCountsAsync(new[] { id })).GetValueOrDefault(id);
        var isCourse = w.Kind == WorkshopKind.Course;
        var installments = ActivityKinds.InstallmentText(w.Price, w.InstallmentCount, en);
        var hasEnglish = en && !string.IsNullOrWhiteSpace(w.TitleEn);

        string label;

        if (isCourse)
        {
            var parts = new List<string> { en ? "COURSE" : "KURS" };

            if (sessions.Count > 1) parts.Add(en ? $"{sessions.Count} LESSONS" : $"{sessions.Count} DERS");

            var level = w.Level ?? CourseLevel.AllLevels;
            // "BAŞLANGIÇ" tek başına anlaşılmıyordu: "BAŞLANGIÇ SEVİYESİ", "HER SEVİYEYE UYGUN"
            parts.Add(en
                ? level switch
                {
                    CourseLevel.Beginner => "BEGINNER LEVEL",
                    CourseLevel.Intermediate => "INTERMEDIATE LEVEL",
                    CourseLevel.Advanced => "ADVANCED LEVEL",
                    _ => "ALL LEVELS WELCOME"
                }
                : level == CourseLevel.AllLevels
                    ? "HER SEVİYEYE UYGUN"
                    : (CourseLevels.Name(level) + " seviyesi").ToUpper(Turkish));

            label = string.Join(" · ", parts);
        }
        else
        {
            label = en
                ? sessions.Count > 1 ? $"WORKSHOP · {sessions.Count} SESSIONS" : "WORKSHOP"
                : sessions.Count > 1 ? $"ATÖLYE · {sessions.Count} BULUŞMA" : "ATÖLYE";
        }

        return new ShareKitDto
        {
            Target = ShareTarget.Workshop,
            IsEnglish = en,
            IsCourse = isCourse,
            Id = w.Id,
            Title = hasEnglish ? w.TitleEn! : w.Title,
            DisplayTitle = hasEnglish ? null : w.DisplayTitle,
            Summary = Pick(en, w.SummaryEn, w.Summary),
            Label = label,
            DateLine = first is null ? null : SessionDates(sessions.Select(s => s.StartDate).ToList(), en),
            TimeLine = first is null ? null : SessionTimes(sessions.Select(s => (s.StartDate, (DateTime?)s.EndDate)).ToList(), en),
            Location = await LocationAsync(w.Location, w.LocationEn, en),
            PriceText = PriceText(w.Price, installments, en),
            SpotsText = SpotsText(w.Capacity, confirmed, en),
            ImageUrl = w.ImageUrl,
            ImageContain = w.ImageContain,
            ImageFocus = w.ImageFocus,
            Color = Colors[Math.Abs(w.Id - 1) % Colors.Length],
            Url = baseUrl + ActivityKinds.PublicPath(w.Kind, w.Slug),
            IsLive = w.IsPublished,
            IsCancelled = w.CancelledAt is not null
        };
    }

    private async Task<ShareKitDto?> FromEventAsync(int id, string baseUrl, bool en)
    {
        var e = await _events.GetByIdAsync(id);

        if (e is null)
        {
            return null;
        }

        var confirmed = (await _events.GetConfirmedCountsAsync(new[] { id })).GetValueOrDefault(id);
        var hasEnglish = en && !string.IsNullOrWhiteSpace(e.TitleEn);
        var multiDay = e.EndDate is DateTime end && end.Date != e.StartDate.Date;

        return new ShareKitDto
        {
            Target = ShareTarget.Event,
            IsEnglish = en,
            Id = e.Id,
            Title = hasEnglish ? e.TitleEn! : e.Title,
            DisplayTitle = hasEnglish ? null : e.DisplayTitle,
            Summary = Pick(en, e.SummaryEn, e.Summary),
            Label = en
                ? "EVENT"
                : string.IsNullOrWhiteSpace(e.Category) ? "ETKİNLİK" : $"ETKİNLİK · {e.Category.ToUpper(Turkish)}",
            Category = e.Category,
            DateLine = multiDay ? $"{DayText(e.StartDate, en)} – {DayText(e.EndDate!.Value, en)}" : DayText(e.StartDate, en),
            TimeLine = SessionTimes(new List<(DateTime, DateTime?)> { (e.StartDate, multiDay ? null : e.EndDate) }, en),
            Location = await LocationAsync(e.Location, e.LocationEn, en),
            PriceText = PriceText(e.Price, ActivityKinds.InstallmentText(e.Price, e.InstallmentCount, en), en),
            SpotsText = e.Participation switch
            {
                ParticipationType.None => null,
                ParticipationType.Rsvp => en ? "Let us know you're coming" : "Katılımını bildir",
                _ => SpotsText(e.Capacity, confirmed, en)
            },
            ImageUrl = e.ImageUrl,
            ImageContain = e.ImageContain,
            ImageFocus = e.ImageFocus,
            Color = Colors[Math.Abs(e.Id - 1) % Colors.Length],
            Url = $"{baseUrl}/etkinlikler/{e.Slug}",
            IsLive = e.IsPublished,
            IsCancelled = e.CancelledAt is not null
        };
    }

    private static string Pick(bool en, string? english, string turkish) =>
        en && !string.IsNullOrWhiteSpace(english) ? english! : turkish;

    /// <summary>
    /// Yer; boşsa ya da Kırmızı Fil'in kendi adresiyse varsayılan yer (Sayfa Metinleri → Etkinlik Yeri, Türkçe / İngilizce).
    /// </summary>
    private async Task<string?> LocationAsync(string? turkish, string? english, bool en)
    {
        var (defaultTurkish, defaultEnglish) = await _siteContent.GetBothAsync(SiteContentKeys.DefaultLocation);
        var isDefault = string.IsNullOrWhiteSpace(turkish)
            || string.Equals(PlaceKey(turkish), PlaceKey(defaultTurkish), StringComparison.OrdinalIgnoreCase);

        var value = isDefault
            ? (en ? defaultEnglish : defaultTurkish)
            : (en && !string.IsNullOrWhiteSpace(english) ? english : turkish);

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>"Ad - Adres" ile "Ad↵Adres" aynı sayılır.</summary>
    private static string PlaceKey(string? value) =>
        string.Join(" ", Regex.Replace(value ?? "", @"\s*(?:[-–—]|\r?\n)\s*", " | ")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // ---------------- Metinler ----------------

    private static string InstagramCaption(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var sb = new StringBuilder();
        sb.AppendLine(k.Title).AppendLine();

        if (!string.IsNullOrWhiteSpace(k.Summary))
        {
            sb.AppendLine(k.Summary.Trim()).AppendLine();
        }

        AppendDetails(sb, k);

        sb.AppendLine(k.IsEnglish
            ? k.Target == ShareTarget.Blog ? "Read the full post via the link in our bio." : "Details and sign-up via the link in our bio."
            : k.Target == ShareTarget.Blog ? "Yazının tamamı profilimizdeki bağlantıda." : "Detaylar ve kayıt profilimizdeki bağlantıda.");

        sb.AppendLine().Append(string.Join(" ", tags));
        return sb.ToString().Trim();
    }

    private static string FacebookText(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var sb = new StringBuilder();
        sb.AppendLine(k.Title).AppendLine();

        if (!string.IsNullOrWhiteSpace(k.Summary))
        {
            sb.AppendLine(k.Summary.Trim()).AppendLine();
        }

        AppendDetails(sb, k);

        sb.AppendLine((k.IsEnglish
            ? k.Target == ShareTarget.Blog ? "Read the full post: " : "Details and sign-up: "
            : k.Target == ShareTarget.Blog ? "Yazının tamamı: " : "Detaylar ve kayıt: ") + k.FacebookUrl);
        sb.AppendLine().Append(string.Join(" ", tags.Take(4)));
        return sb.ToString().Trim();
    }

    /// <summary>280 karakteri aşmayacak şekilde: başlık, tarih, kısaltılmış özet, bağlantı, iki etiket.</summary>
    private static string XText(ShareKitDto k, IReadOnlyList<string> tags)
    {
        var url = WithSource(k, "x", "social");
        var head = k.WhenText is null ? k.Title : $"{k.Title} · {k.WhenText}";
        var tail = string.Join(" ", tags.Take(2));

        // satır sonları da birer karakter sayılır
        var budget = XLimit - XLinkLength - head.Length - tail.Length - 6;
        var summary = (k.Summary ?? "").Trim();

        if (budget < 20)
        {
            summary = "";
        }
        else if (summary.Length > budget)
        {
            summary = summary[..(budget - 1)].TrimEnd() + "…";
        }

        var parts = new List<string> { head };

        if (summary.Length > 0)
        {
            parts.Add(summary);
        }

        parts.Add(url);
        parts.Add(tail);

        return string.Join("\n", parts);
    }

    private static string WhatsAppText(ShareKitDto k)
    {
        var url = WithSource(k, "whatsapp", "social");
        var head = k.WhenText is null ? k.Title : $"{k.Title} ({k.WhenText})";
        return $"{head}\n{k.Summary?.Trim()}\n{url}".Trim();
    }

    private static void AppendDetails(StringBuilder sb, ShareKitDto k)
    {
        var any = false;

        if (k.IsCancelled)
        {
            sb.AppendLine(k.IsEnglish ? "❌ CANCELLED" : "❌ İPTAL EDİLDİ");
            any = true;
        }

        if (k.DateLine is not null) { sb.AppendLine("📅 " + k.DateLine); any = true; }
        if (k.TimeLine is not null) { sb.AppendLine("🕒 " + k.TimeLine); any = true; }
        if (!string.IsNullOrWhiteSpace(k.Location)) { sb.AppendLine("📍 " + k.Location); any = true; }
        if (k.PriceText is not null) { sb.AppendLine("🎟️ " + k.PriceText); any = true; }
        if (k.SpotsText is not null) { sb.AppendLine("👥 " + k.SpotsText); any = true; }

        if (any)
        {
            sb.AppendLine();
        }
    }

    private static IReadOnlyList<string> Hashtags(ShareKitDto k)
    {
        var tags = new List<string> { "#kırmızıfil" };

        tags.Add(k.Target switch
        {
            ShareTarget.Workshop => k.IsEnglish ? (k.IsCourse ? "#course" : "#workshop") : (k.IsCourse ? "#kurs" : "#atölye"),
            ShareTarget.Event => k.IsEnglish ? "#event" : "#etkinlik",
            _ => "#blog"
        });

        var category = (k.Category ?? "").Trim();
        var lower = category.ToLower(Turkish);

        if (lower.Contains("repair") || lower.Contains("tamir")) { tags.Add("#tamir"); tags.Add("#onarım"); tags.Add("#repaircafe"); }
        if (lower.Contains("ikinci el")) { tags.Add("#ikinciel"); tags.Add("#döngüselekonomi"); }

        // Kategori adını da etikete çevir (örn. "Film Gösterimi" → #filmgösterimi)
        if (category.Length > 0)
        {
            var tag = "#" + new string(category.ToLower(Turkish).Where(char.IsLetterOrDigit).ToArray());

            if (tag.Length > 2 && !tags.Contains(tag))
            {
                tags.Add(tag);
            }
        }

        tags.Add("#ankara");
        return tags.Distinct().ToList();
    }

    /// <summary>
    /// "Kırmızı Fil Atölye - Kavaklıdere Mah. …" → "KIRMIZI FİL ATÖLYE\nKavaklıdere Mah. …": yerin adı büyük harfle bir satırda,
    /// adres altında (ilk " - " ya da " – " işaretinden bölünür). İşaret yoksa olduğu gibi.
    /// </summary>
    private static string? LocationLines(string? location, bool en)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return location;
        }

        // Satır başı varsa ilk satır yerin adı; yoksa ilk " - " işaretinden bölünür
        var text = location.Trim().Replace("\r\n", "\n");
        var match = text.Contains('\n')
            ? Regex.Match(text, @"^([^\n]+)\n([\s\S]+)$")
            : Regex.Match(text, @"^(.{3,}?)\s+[-–—]\s+(.{3,})$");
        return match.Success
            ? $"{match.Groups[1].Value.Trim().ToUpper(Turkish)}\n{match.Groups[2].Value.Trim()}"
            : text;
    }

    /// <summary>TR: "9 Ocak Cumartesi" · EN: "Saturday 9 January".</summary>
    private static string DayText(DateTime day, bool en) =>
        en ? day.ToString("dddd d MMMM", English) : day.ToString("d MMMM dddd", Turkish);

    /// <summary>
    /// Ders/oturum günleri tek satırda. TR: "9 / 16 / 23 / 30 Ocak Cumartesi" (ay değişirse "26 Aralık, 2 / 9 Ocak Cumartesi").
    /// EN: "Saturdays 9 / 16 / 23 / 30 January". Günlerin hepsi aynı haftanın günüyse gün adı eklenir.
    /// </summary>
    private static string SessionDates(IReadOnlyList<DateTime> starts, bool en)
    {
        if (starts.Count == 1)
        {
            return DayText(starts[0], en);
        }

        var culture = en ? English : Turkish;
        var months = starts
            .GroupBy(d => (d.Year, d.Month))
            .Select(g => string.Join(" / ", g.Select(d => d.Day)) + " " + g.First().ToString("MMMM", culture));

        var text = string.Join(", ", months);
        var sameWeekday = starts.All(d => d.DayOfWeek == starts[0].DayOfWeek);

        if (!sameWeekday)
        {
            return text;
        }

        return en ? $"{starts[0].ToString("dddd", English)}s {text}" : $"{text} {starts[0].ToString("dddd", Turkish)}";
    }

    /// <summary>TR "Saat: 12.00–15.00" · EN "Time: 12.00–15.00"; dersler farklı saatlerdeyse ilk dersin saati.</summary>
    private static string SessionTimes(IReadOnlyList<(DateTime Start, DateTime? End)> sessions, bool en)
    {
        var (start, end) = sessions[0];
        var prefix = en ? "Time" : "Saat";
        var text = end is DateTime e && e.Date == start.Date
            ? $"{prefix}: {start:HH\\.mm}–{e:HH\\.mm}"
            : $"{prefix}: {start:HH\\.mm}";

        var same = sessions.All(s => s.Start.TimeOfDay == start.TimeOfDay && s.End?.TimeOfDay == end?.TimeOfDay);
        return same || sessions.Count == 1 ? text : text + (en ? " (first lesson)" : " (ilk ders)");
    }

    /// <summary>"3.900 TL" ya da "3.900 TL (veya 3 × 1.300 TL taksit)"; 0 → "Ücretsiz" / "Free".</summary>
    private static string PriceText(decimal price, string? installments, bool en)
    {
        if (price <= 0)
        {
            return en ? "Free" : "Ücretsiz";
        }

        return installments is null
            ? MoneyFormat.Tl(price)
            : $"{MoneyFormat.Tl(price)} ({(en ? "or" : "veya")} {installments})";
    }

    private static string? SpotsText(int? capacity, int confirmed, bool en)
    {
        if (capacity is null)
        {
            return en ? "Unlimited spots" : "Kontenjan sınırsız";
        }

        var left = capacity.Value - confirmed;

        if (left <= 0)
        {
            return en ? "Fully booked · waiting list open" : "Kontenjan dolu · bekleme listesi açık";
        }

        var limited = en ? $"Limited to {capacity} people" : $"{capacity} kişi ile sınırlıdır";

        return left < capacity && left <= 2
            ? limited + (en ? $" · only {left} left" : $" · son {left} yer")
            : limited;
    }

    /// <summary>Kaynak etiketli bağlantı; İngilizcede site önce İngilizceye geçer, sonra sayfa açılır.</summary>
    private static string WithSource(ShareKitDto kit, string source, string medium)
    {
        var url = $"{kit.Url}?utm_source={source}&utm_medium={medium}";

        if (!kit.IsEnglish || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url;
        }

        return $"{uri.GetLeftPart(UriPartial.Authority)}/dil/en?donus={Uri.EscapeDataString(uri.PathAndQuery)}";
    }
}
