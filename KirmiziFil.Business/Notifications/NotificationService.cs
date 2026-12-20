using System.Globalization;
using System.Net;
using System.Text;
using KirmiziFil.Business.Services;
using KirmiziFil.Business.Visitors;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Ziyaretçiye giden e-postalar kayıt sırasında seçilen dilde (Türkçe ya da İngilizce) gider;
/// İngilizcede atölye/etkinliğin İngilizce başlığı ve yeri (varsa) kullanılır, bağlantılar siteyi İngilizce açar.
/// Panel kullanıcılarına ve düzenleyenlere giden e-postalar Türkçedir.
/// </summary>
public class NotificationService : INotificationService
{
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly CultureInfo English = new("en-GB");

    private readonly IEmailSender _sender;
    private readonly EmailOptions _options;
    private readonly IVisitorTokenService _tokens;
    private readonly IWorkshopRepository _workshops;
    private readonly IEventRepository _events;
    private readonly IPaymentService _payments;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IEmailSender sender,
        IOptions<EmailOptions> options,
        IVisitorTokenService tokens,
        IWorkshopRepository workshops,
        IEventRepository events,
        IPaymentService payments,
        ILogger<NotificationService> logger)
    {
        _sender = sender;
        _options = options.Value;
        _tokens = tokens;
        _workshops = workshops;
        _events = events;
        _payments = payments;
        _logger = logger;
    }

    public async Task<bool> PaymentConfirmedAsync(ActivityInfo activity, IRegistration registration)
    {
        var en = IsEnglish(registration);
        activity = await ForLanguageAsync(activity, en);
        var amount = Money(registration.DepositAmount ?? 0);

        return await SendToAsync(registration,
            en ? $"Payment received – your place is confirmed: {activity.Title}" : $"Ödemen alındı, yerin kesin: {activity.Title}",
            Greeting(registration.FullName, en),
            en
                ? new[]
                {
                    $"We've received your reservation fee ({amount}) for {activity.Title}. Your place is confirmed!",
                    "The fee is deducted from the total price; you pay the rest at the gathering."
                }
                : new[]
                {
                    $"{activity.Title} için rezervasyon ücretin ({amount}) bize ulaştı. Yerin kesinleşti!",
                    "Bu tutar toplam ücretten düşülür; kalanını buluşmada ödersin."
                },
            activity, payment: false);
    }

    public async Task<bool> PaymentExpiredAsync(ActivityInfo activity, IRegistration registration)
    {
        var en = IsEnglish(registration);
        activity = await ForLanguageAsync(activity, en);

        return await SendToAsync(registration,
            en ? $"Registration cancelled (no payment): {activity.Title}" : $"Ödeme gelmediği için kaydın iptal edildi: {activity.Title}",
            Greeting(registration.FullName, en),
            en
                ? new[]
                {
                    $"We didn't receive the reservation fee for {activity.Title} in time, so your registration has been cancelled and the place has gone to the next person on the waiting list.",
                    "If you have already paid or think this is a mistake, please write to us straight away; if there's still room, we'll restore your registration."
                }
                : new[]
                {
                    $"{activity.Title} için rezervasyon ücreti süresinde bize ulaşmadığı için kaydın iptal edildi ve yer bekleme listesindeki sıradaki kişiye geçti.",
                    "Ödemeyi yaptıysan ya da bir yanlışlık olduğunu düşünüyorsan bize hemen yaz; yer varsa kaydını geri alırız."
                },
            activity, payment: false);
    }

    public async Task RegistrationCreatedAsync(ActivityInfo activity, IRegistration registration)
    {
        var en = IsEnglish(registration);
        activity = await ForLanguageAsync(activity, en);

        if (registration.Status == RegistrationStatus.Confirmed)
        {
            await SendToAsync(registration,
                en ? $"You're registered: {activity.Title}" : $"Kaydın alındı: {activity.Title}",
                Greeting(registration.FullName, en),
                en
                    ? new[]
                    {
                        $"Your place at {activity.Title} is confirmed. We can't wait to see you!",
                        "If you can't make it, please let us know so we can give your place to someone on the waiting list."
                    }
                    : new[]
                    {
                        $"{activity.Title} için kaydın onaylandı. Seni aramızda görmek için sabırsızlanıyoruz!",
                        "Gelemeyeceksen bize haber verirsen yerini bekleme listesindeki birine verebiliriz."
                    },
                activity);
            return;
        }

        await SendToAsync(registration,
            en ? $"You're on the waiting list: {activity.Title}" : $"Bekleme listesindesin: {activity.Title}",
            Greeting(registration.FullName, en),
            en
                ? new[]
                {
                    $"{activity.Title} is fully booked, so we've put you on the waiting list.",
                    "If a place opens up, your registration will be confirmed automatically and we'll email you again."
                }
                : new[]
                {
                    $"{activity.Title} için kontenjan dolu olduğundan bekleme listesine alındın.",
                    "Bir yer açılırsa kaydın kendiliğinden onaylanır ve sana yeniden e-posta göndeririz."
                },
            activity);
    }

    public async Task PromotedAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations)
    {
        foreach (var registration in registrations)
        {
            var en = IsEnglish(registration);
            var localized = await ForLanguageAsync(activity, en);

            await SendToAsync(registration,
                en ? $"A place opened up – you're confirmed: {localized.Title}" : $"Yer açıldı, kaydın onaylandı: {localized.Title}",
                Greeting(registration.FullName, en),
                en
                    ? new[]
                    {
                        $"Good news! A place opened up at {localized.Title} and your registration from the waiting list is now confirmed.",
                        "If you can't make it, please let us know so we can give your place to the next person."
                    }
                    : new[]
                    {
                        $"Müjde! {localized.Title} için bir yer açıldı ve bekleme listesindeki kaydın onaylandı.",
                        "Gelemeyeceksen bize haber verirsen yerini sıradaki kişiye verebiliriz."
                    },
                localized);
        }
    }

    public async Task<int> ActivityCancelledAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations, string message)
    {
        var sent = 0;

        foreach (var registration in registrations)
        {
            var en = IsEnglish(registration);
            var localized = await ForLanguageAsync(activity, en);

            var paragraphs = message
                .Replace("{ad}", registration.FullName)
                .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            if (en)
            {
                // Ekibin mesajı Türkçe yazılır; İngilizce kayıtlılara kısa bir İngilizce açıklama eklenir
                paragraphs.Insert(0, $"Hi {registration.FullName}, unfortunately {localized.Title} has been cancelled. Here is the message from the Kırmızı Fil team (in Turkish):");
            }

            if (await SendToAsync(registration, en ? $"Cancelled: {localized.Title}" : $"İptal: {localized.Title}", null, paragraphs, localized, payment: false))
            {
                sent++;
            }
        }

        return sent;
    }

    public async Task RegistrationCancelledAsync(ActivityInfo activity, IRegistration registration, bool byVisitor)
    {
        var en = IsEnglish(registration);
        activity = await ForLanguageAsync(activity, en);

        var paragraphs = (byVisitor, en) switch
        {
            (true, true) => new[]
            {
                $"You've cancelled your registration for {activity.Title}.",
                "Thank you for letting us know – we can give your place to someone on the waiting list. If you change your mind, you can register again while places are available."
            },
            (true, false) => new[]
            {
                $"{activity.Title} için kaydını iptal ettin.",
                "Haber verdiğin için teşekkürler; yerini bekleme listesindeki birine verebiliriz. Fikrini değiştirirsen yer varsa yeniden kayıt olabilirsin."
            },
            (false, true) => new[]
            {
                $"Your registration for {activity.Title} has been cancelled by the Kırmızı Fil team.",
                "If you think this is a mistake, please get in touch with us."
            },
            (false, false) => new[]
            {
                $"{activity.Title} için kaydın Kırmızı Fil ekibi tarafından iptal edildi.",
                "Bir yanlışlık olduğunu düşünüyorsan bizimle iletişime geç."
            }
        };

        await SendToAsync(registration,
            en ? $"Registration cancelled: {activity.Title}" : $"Kaydın iptal edildi: {activity.Title}",
            Greeting(registration.FullName, en), paragraphs, activity, payment: false);
    }

    /// <summary>activity, subject ve intro çağıran tarafından kaydın dilinde hazırlanır (bkz. ReminderService).</summary>
    public Task<bool> ReminderAsync(ActivityInfo activity, IRegistration registration, string subject, string intro)
    {
        var en = IsEnglish(registration);

        return SendToAsync(registration, subject, Greeting(registration.FullName, en),
            new[]
            {
                intro,
                en
                    ? "If you can't make it, please cancel your registration so we can give your place to someone on the waiting list."
                    : "Gelemeyeceksen kaydını iptal edersen yerini bekleme listesindeki birine verebiliriz."
            },
            activity);
    }

    /// <summary>Kod isteği sitede yapılır: e-posta o anda seçili dilde gider.</summary>
    public Task<bool> BlogSubmissionReceivedAsync(string to, string name, string title, bool english)
    {
        return english
            ? SendAsync(to, name,
                $"We received your post: {title}",
                $"Hi {name},",
                new[]
                {
                    $"Thank you for writing for the Kırmızı Fil blog! We received your post “{title}”.",
                    "Our editors will read it and may make small edits. If it's published, we'll send you the link. This can take a few weeks; thanks for your patience."
                },
                null,
                (PageUrl("/blog", true), "Visit the blog"),
                "You received this email because you sent a post to the Kırmızı Fil blog.",
                english: true)
            : SendAsync(to, name,
                $"Yazın bize ulaştı: {title}",
                $"Merhaba {name},",
                new[]
                {
                    $"Kırmızı Fil blogu için yazdığın için teşekkürler! “{title}” başlıklı yazın bize ulaştı.",
                    "Editörlerimiz yazını okuyacak, gerekirse küçük düzenlemeler yapacak. Yayınlanırsa bağlantısını sana göndereceğiz. Bu birkaç hafta sürebilir; sabrın için teşekkürler."
                },
                null,
                (Url("/blog"), "Bloga göz at"),
                "Bu e-postayı Kırmızı Fil bloguna yazı gönderdiğin için aldın.");
    }

    public Task<bool> BlogSubmissionPublishedAsync(string to, string name, string title, string path, DateTime publishAt, bool english)
    {
        var later = publishAt > DateTime.Now.AddMinutes(5);

        return english
            ? SendAsync(to, name,
                later ? $"Your post will be published: {title}" : $"Your post is live: {title}",
                $"Hi {name},",
                new[]
                {
                    later
                        ? $"Great news: your post “{title}” will be published on the Kırmızı Fil blog on {publishAt.ToString("d MMMM, HH:mm", English)}, under your name."
                        : $"Great news: your post “{title}” is now live on the Kırmızı Fil blog, under your name.",
                    "Thank you for sharing it with us. Feel free to share the link with your friends!"
                },
                null,
                (PageUrl(path, true), "Read your post"),
                "You received this email because you sent a post to the Kırmızı Fil blog.",
                english: true)
            : SendAsync(to, name,
                later ? $"Yazın yayınlanacak: {title}" : $"Yazın yayında: {title}",
                $"Merhaba {name},",
                new[]
                {
                    later
                        ? $"Güzel haber: “{title}” başlıklı yazın {publishAt.ToString("d MMMM, HH:mm", Turkish)}'te Kırmızı Fil blogunda senin adınla yayınlanacak."
                        : $"Güzel haber: “{title}” başlıklı yazın Kırmızı Fil blogunda senin adınla yayında.",
                    "Bizimle paylaştığın için teşekkürler. Bağlantıyı arkadaşlarınla paylaşabilirsin!"
                },
                null,
                (Url(path), "Yazını oku"),
                "Bu e-postayı Kırmızı Fil bloguna yazı gönderdiğin için aldın.");
    }

    public Task<bool> VisitorCodeAsync(string email, string code)
    {
        var en = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == RegistrationLanguages.English;

        return en
            ? SendAsync(email, null,
                $"Your Kırmızı Fil verification code: {code}",
                null,
                new[]
                {
                    $"Your verification code for the “My registrations” page: {code}",
                    "The code is valid for 15 minutes. If you didn't request it, you can ignore this email."
                },
                null,
                (PageUrl("/kayitlarim", true), "Open My registrations"),
                "You received this email because a code was requested to view your registrations at Kırmızı Fil.",
                english: true)
            : SendAsync(email, null,
                $"Kırmızı Fil doğrulama kodun: {code}",
                null,
                new[]
                {
                    $"“Kayıtlarım” sayfası için doğrulama kodun: {code}",
                    "Kod 15 dakika geçerli. Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin."
                },
                null,
                (Url("/kayitlarim"), "Kayıtlarım sayfasını aç"),
                "Bu e-postayı Kırmızı Fil'de kayıtlarını görmek için kod istendiği için aldın.");
    }

    public async Task DecisionDueAsync(ActivityInfo activity, int confirmed, int minimum, IEnumerable<string> adminEmails)
    {
        var panelUrl = $"{_options.SiteUrl.TrimEnd('/')}/admin/{activity.AdminSlug}/{activity.Id}/kayitlar";

        foreach (var email in adminEmails)
        {
            await SendAsync(email, null,
                $"Karar zamanı: {activity.Title} ({confirmed}/{minimum} kayıt)",
                null,
                new[]
                {
                    $"{activity.Title} için asgari katılımcı sayısına ulaşılmadı: {confirmed} onaylı kayıt var, en az {minimum} gerekiyordu.",
                    "Kayıt listesinden “İptal et ve bildir” ya da “Yine de yap” diyebilirsin."
                },
                activity,
                (panelUrl, "Kayıt listesini aç"));
        }
    }

    public Task<bool> OrganizerInviteAsync(ActivityInfo activity, string to, string toName, string url, DateTime expiresAt)
    {
        return SendAsync(to, toName,
            $"Düzenleyen bağlantın: {activity.Title}",
            $"Merhaba {toName},",
            new[]
            {
                $"{activity.Title} için kayıt listesini görebileceğin, katılımcılara mesaj gönderebileceğin ve yoklama alabileceğin kişisel bağlantın aşağıda.",
                "İlk girişte katılımcıların kişisel bilgilerini gizli tutacağına dair kısa bir taahhüdü onaylaman istenecek.",
                $"Bağlantı yalnızca sana özel: kimseyle paylaşma. {expiresAt.ToString("d MMMM yyyy", Turkish)} tarihine kadar geçerli."
            },
            activity,
            (url, "Düzenleyen sayfasını aç"),
            "Bu e-postayı Kırmızı Fil ekibi seni bu buluşmanın düzenleyeni olarak eklediği için aldın.");
    }

    public async Task<bool> OrganizerMessageAsync(ActivityInfo activity, string to, string toName, string organizerName, string organizerEmail,
        string subject, string message, bool english = false)
    {
        var localized = await ForLanguageAsync(activity, english);
        var noun = english ? NounEn(activity) : activity.Noun;

        var paragraphs = message.Replace("{ad}", toName)
            .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Append(english ? $"{organizerName}\n{Capitalize(noun)} organiser" : $"{organizerName}\n{Capitalize(noun)} düzenleyeni");

        return await SendAsync(to, toName,
            $"{localized.Title}: {subject}",
            Greeting(toName, english),
            paragraphs,
            localized,
            (PageUrl(activity.PublicPath, english), english ? $"Open the {noun} page" : $"{Capitalize(noun)} sayfasını aç"),
            english
                ? $"{organizerName}, the organiser of {localized.Title}, sent you this email through Kırmızı Fil because of your registration. If you reply, your message goes straight to them ({organizerEmail})."
                : $"Bu e-postayı {activity.Title} kaydın nedeniyle düzenleyen {organizerName}, Kırmızı Fil üzerinden gönderdi. Yanıtla dersen doğrudan ona ({organizerEmail}) ulaşır.",
            replyTo: organizerEmail,
            english: english);
    }

    /// <param name="payment">Rezervasyon ücreti bekleniyorsa ödeme bilgisi (IBAN, tutar, kod, son zaman) eklensin mi?</param>
    private async Task<bool> SendToAsync(IRegistration registration, string subject, string? greeting, IEnumerable<string> paragraphs,
        ActivityInfo activity, bool payment = true)
    {
        if (string.IsNullOrWhiteSpace(registration.Email))
        {
            return false;
        }

        var en = IsEnglish(registration);
        var noun = en ? NounEn(activity) : activity.Noun;

        if (payment && RegistrationPayments.IsAwaiting(registration) && registration.PaymentDueAt is not null)
        {
            var info = _payments.Describe(activity, registration, await _payments.GetSettingsAsync());

            if (info is not null)
            {
                paragraphs = paragraphs.Concat(PaymentParagraphs(info, en));
            }
        }

        // Kayıtlarını görmek, iptal etmek ve hatırlatmaları telefona almak için imzalı bağlantı
        var manage = PageUrl("/kayitlarim?t=" + Uri.EscapeDataString(_tokens.CreateEmailToken(registration.Email)), en);

        return await SendAsync(registration.Email, registration.FullName, subject, greeting, paragraphs, activity,
            (PageUrl(activity.PublicPath, en), en ? $"Open the {noun} page" : $"{Capitalize(noun)} sayfasını aç"),
            secondary: (manage, en
                ? "My registrations: view or cancel your registrations, get reminders on your phone"
                : "Kayıtlarım: kayıtlarını gör, iptal et, hatırlatmaları telefonuna al"),
            english: en);
    }

    public Task<bool> PanelAsync(string to, string? toName, string subject, string body, string path)
    {
        return SendAsync(to, toName, subject,
            string.IsNullOrWhiteSpace(toName) ? null : $"Merhaba {toName},",
            new[] { body },
            null,
            (Url(path), "Panelde aç"),
            "Bu e-postayı Kırmızı Fil yönetim panelindeki bildirim tercihlerin nedeniyle aldın. Panelde Bildirimler → Ayarlar'dan değiştirebilirsin.");
    }

    public Task<bool> MeetingNotesAsync(string to, string? toName, string subject, string intro, string notes, string? panelPath)
    {
        return SendAsync(to, toName, subject,
            string.IsNullOrWhiteSpace(toName) ? null : $"Merhaba {toName},",
            new[] { intro, notes },
            null,
            panelPath is null ? null : (Url(panelPath), "Panelde aç"),
            "Bu e-postayı Kırmızı Fil'deki bu toplantıya katılımcı olarak eklendiğin için aldın.");
    }

    private async Task<bool> SendAsync(
        string to, string? toName, string subject, string? greeting, IEnumerable<string> paragraphs,
        ActivityInfo? activity, (string Url, string Text)? button, string? footer = null, (string Url, string Text)? secondary = null,
        string? replyTo = null, bool english = false)
    {
        var lines = paragraphs.Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
        var details = activity is null ? new List<string>() : Details(activity, english);
        var defaultFooter = english
            ? "You received this email because of your registration at Kırmızı Fil."
            : "Bu e-postayı Kırmızı Fil'deki kaydınla ilgili olduğu için aldın.";

        var html = new StringBuilder();
        html.Append($"<!DOCTYPE html><html lang=\"{(english ? "en" : "tr")}\"><body style=\"margin:0;background:#F3F2EF;font-family:Arial,Helvetica,sans-serif;color:#1C1B18\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr><td align=\"center\" style=\"padding:24px 12px\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:560px;background:#FFFFFF;border-radius:8px;overflow:hidden\">");
        html.Append("<tr><td style=\"background:#C94F3D;color:#FFFFFF;padding:18px 24px;font-size:20px;font-weight:bold\">Kırmızı Fil</td></tr>");
        html.Append("<tr><td style=\"padding:24px;font-size:15px;line-height:1.6\">");

        if (greeting is not null)
        {
            html.Append($"<p style=\"margin:0 0 16px\">{Encode(greeting)}</p>");
        }

        foreach (var line in lines)
        {
            html.Append($"<p style=\"margin:0 0 16px\">{Encode(line).Replace("\n", "<br>")}</p>");
        }

        if (details.Count > 0)
        {
            html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:8px 0 20px;background:#FAFAF9;border-radius:6px;width:100%\"><tr><td style=\"padding:12px 16px;font-size:14px\">");
            html.Append($"<strong>{Encode(activity!.Title)}</strong><br>");
            html.Append(string.Join("<br>", details.Select(Encode)));
            html.Append("</td></tr></table>");
        }

        if (button is { } main)
        {
            html.Append($"<p style=\"margin:0 0 8px\"><a href=\"{Encode(main.Url)}\" style=\"display:inline-block;background:#C94F3D;color:#FFFFFF;text-decoration:none;padding:10px 18px;border-radius:4px;font-weight:bold\">{Encode(main.Text)}</a></p>");
        }

        if (secondary is { } link)
        {
            html.Append($"<p style=\"margin:12px 0 0;font-size:13px\"><a href=\"{Encode(link.Url)}\" style=\"color:#953729\">{Encode(link.Text)}</a></p>");
        }
        html.Append("</td></tr>");
        html.Append($"<tr><td style=\"padding:16px 24px;font-size:12px;color:#605C54;border-top:1px solid #E6E4DF\">{Encode(footer ?? defaultFooter)}</td></tr>");
        html.Append("</table></td></tr></table></body></html>");

        var text = new StringBuilder();

        if (greeting is not null)
        {
            text.AppendLine(greeting).AppendLine();
        }

        foreach (var line in lines)
        {
            text.AppendLine(line).AppendLine();
        }

        if (details.Count > 0)
        {
            text.AppendLine(activity!.Title);
            details.ForEach(d => text.AppendLine(d));
            text.AppendLine();
        }

        if (button is { } mainText)
        {
            text.AppendLine($"{mainText.Text}: {mainText.Url}").AppendLine();
        }

        if (secondary is { } textLink)
        {
            text.AppendLine($"{textLink.Text}: {textLink.Url}").AppendLine();
        }
        text.AppendLine("Kırmızı Fil");

        try
        {
            await _sender.SendAsync(new EmailMessage(to, toName, subject, html.ToString(), text.ToString(), replyTo));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "E-posta gönderilemedi: {Subject} → {To}", subject, to);
            return false;
        }
    }

    /// <summary>İngilizce e-postada atölye/etkinliğin İngilizce başlığı ve yeri (girilmişse).</summary>
    private async Task<ActivityInfo> ForLanguageAsync(ActivityInfo activity, bool english)
    {
        if (!english)
        {
            return activity;
        }

        try
        {
            if (activity.Target == RegistrationTarget.Event)
            {
                if (await _events.GetByIdAsync(activity.Id) is { } ev)
                {
                    return activity with { Title = Pick(ev.TitleEn, activity.Title), Location = PickOptional(ev.LocationEn, activity.Location) };
                }
            }
            else if (await _workshops.GetByIdAsync(activity.Id) is { } workshop)
            {
                return activity with { Title = Pick(workshop.TitleEn, activity.Title), Location = PickOptional(workshop.LocationEn, activity.Location) };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "İngilizce başlık alınamadı: {Target} {Id}", activity.Target, activity.Id);
        }

        return activity;
    }

    private static IEnumerable<string> PaymentParagraphs(PaymentInfoDto info, bool english)
    {
        var amount = Money(info.Amount);
        var due = info.DueAt!.Value;

        if (english)
        {
            yield return $"Reservation fee: {amount}. To confirm your place, please pay by bank transfer by {due.ToString("dddd d MMMM, HH:mm", English)}:";
            yield return $"IBAN: {info.Iban}\nRecipient: {info.Recipient}\nAmount: {amount}\nReference (write in the transfer description): {info.Reference}";
            yield return "If the payment doesn't arrive in time, your registration is cancelled automatically and the place goes to the next person. The reservation fee is non-refundable; it is deducted from the total price.";
        }
        else
        {
            yield return $"Rezervasyon ücreti: {amount}. Yerini kesinleştirmek için {due.ToString("d MMMM dddd, HH:mm", Turkish)}'e kadar havale/EFT ile öde:";
            yield return $"IBAN: {info.Iban}\nAlıcı: {info.Recipient}\nTutar: {amount}\nAçıklama (havale açıklamasına yaz): {info.Reference}";
            yield return "Ödeme süresinde gelmezse kaydın kendiliğinden iptal olur ve yer sıradaki kişiye geçer. Rezervasyon ücreti iade edilmez; toplam ücretten düşülür.";
        }
    }

    private static string Money(decimal amount) => MoneyFormat.Tl(amount);

    private static string Pick(string? english, string fallback) => string.IsNullOrWhiteSpace(english) ? fallback : english;

    private static string? PickOptional(string? english, string? fallback) => string.IsNullOrWhiteSpace(english) ? fallback : english;

    private static bool IsEnglish(IRegistration registration) => RegistrationLanguages.IsEnglish(registration);

    private static string Greeting(string name, bool english) => english ? $"Hi {name}," : $"Merhaba {name},";

    private static string NounEn(ActivityInfo activity) =>
        activity.Target == RegistrationTarget.Event ? "event" : activity.IsCourse ? "course" : "workshop";

    private static List<string> Details(ActivityInfo activity, bool english = false)
    {
        var details = new List<string>();

        if (activity.StartsAt is DateTime start)
        {
            details.Add(english
                ? start.ToString("dddd d MMMM yyyy, HH:mm", English)
                : start.ToString("d MMMM yyyy, dddd HH:mm", Turkish));
        }

        if (!string.IsNullOrWhiteSpace(activity.Location))
        {
            // Yer iki satır olabilir ("Kırmızı Fil Atölye↵Adres"): e-postada tek satır
            details.Add(System.Text.RegularExpressions.Regex.Replace(activity.Location.Trim(), @"\s*\r?\n\s*", ", "));
        }

        return details;
    }

    private string Url(string path) => _options.SiteUrl.TrimEnd('/') + path;

    /// <summary>İngilizcede bağlantı önce siteyi İngilizceye çevirir, sonra sayfayı açar.</summary>
    private string PageUrl(string path, bool english) =>
        english ? Url("/dil/en?donus=" + Uri.EscapeDataString(path)) : Url(path);

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string Capitalize(string value) =>
        value.Length == 0 ? value : char.ToUpper(value[0], Turkish) + value[1..];
}
