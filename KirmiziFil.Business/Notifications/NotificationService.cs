using System.Globalization;
using System.Net;
using System.Text;
using KirmiziFil.Business.Visitors;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Notifications;

public class NotificationService : INotificationService
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    private readonly IEmailSender _sender;
    private readonly EmailOptions _options;
    private readonly IVisitorTokenService _tokens;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IEmailSender sender, IOptions<EmailOptions> options, IVisitorTokenService tokens, ILogger<NotificationService> logger)
    {
        _sender = sender;
        _options = options.Value;
        _tokens = tokens;
        _logger = logger;
    }

    public Task RegistrationCreatedAsync(ActivityInfo activity, IRegistration registration)
    {
        if (registration.Status == RegistrationStatus.Confirmed)
        {
            return SendToAsync(registration,
                $"Kaydın alındı: {activity.Title}",
                $"Merhaba {registration.FullName},",
                new[]
                {
                    $"{activity.Title} için kaydın onaylandı. Seni aramızda görmek için sabırsızlanıyoruz!",
                    "Gelemeyeceksen bize haber verirsen yerini bekleme listesindeki birine verebiliriz."
                },
                activity);
        }

        return SendToAsync(registration,
            $"Bekleme listesindesin: {activity.Title}",
            $"Merhaba {registration.FullName},",
            new[]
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
            await SendToAsync(registration,
                $"Yer açıldı, kaydın onaylandı: {activity.Title}",
                $"Merhaba {registration.FullName},",
                new[]
                {
                    $"Müjde! {activity.Title} için bir yer açıldı ve bekleme listesindeki kaydın onaylandı.",
                    "Gelemeyeceksen bize haber verirsen yerini sıradaki kişiye verebiliriz."
                },
                activity);
        }
    }

    public async Task<int> ActivityCancelledAsync(ActivityInfo activity, IEnumerable<IRegistration> registrations, string message)
    {
        var sent = 0;

        foreach (var registration in registrations)
        {
            var paragraphs = message
                .Replace("{ad}", registration.FullName)
                .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

            if (await SendToAsync(registration, $"İptal: {activity.Title}", null, paragraphs, activity))
            {
                sent++;
            }
        }

        return sent;
    }

    public Task RegistrationCancelledAsync(ActivityInfo activity, IRegistration registration, bool byVisitor)
    {
        var paragraphs = byVisitor
            ? new[]
            {
                $"{activity.Title} için kaydını iptal ettin.",
                "Haber verdiğin için teşekkürler; yerini bekleme listesindeki birine verebiliriz. Fikrini değiştirirsen yer varsa yeniden kayıt olabilirsin."
            }
            : new[]
            {
                $"{activity.Title} için kaydın Kırmızı Fil ekibi tarafından iptal edildi.",
                "Bir yanlışlık olduğunu düşünüyorsan bizimle iletişime geç."
            };

        return SendToAsync(registration, $"Kaydın iptal edildi: {activity.Title}", $"Merhaba {registration.FullName},", paragraphs, activity);
    }

    public Task<bool> ReminderAsync(ActivityInfo activity, IRegistration registration, string subject, string intro)
    {
        return SendToAsync(registration, subject, $"Merhaba {registration.FullName},",
            new[]
            {
                intro,
                "Gelemeyeceksen kaydını iptal edersen yerini bekleme listesindeki birine verebiliriz."
            },
            activity);
    }

    public Task<bool> VisitorCodeAsync(string email, string code)
    {
        return SendAsync(email, null,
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

    public Task<bool> OrganizerMessageAsync(ActivityInfo activity, string to, string toName, string organizerName, string organizerEmail, string subject, string message)
    {
        var paragraphs = message.Replace("{ad}", toName)
            .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Append($"{organizerName}\n{Capitalize(activity.Noun)} düzenleyeni");

        return SendAsync(to, toName,
            $"{activity.Title}: {subject}",
            $"Merhaba {toName},",
            paragraphs,
            activity,
            (Url(activity.PublicPath), $"{Capitalize(activity.Noun)} sayfasını aç"),
            $"Bu e-postayı {activity.Title} kaydın nedeniyle düzenleyen {organizerName}, Kırmızı Fil üzerinden gönderdi. Yanıtla dersen doğrudan ona ({organizerEmail}) ulaşır.",
            replyTo: organizerEmail);
    }

    private Task<bool> SendToAsync(IRegistration registration, string subject, string? greeting, IEnumerable<string> paragraphs, ActivityInfo activity)
    {
        if (string.IsNullOrWhiteSpace(registration.Email))
        {
            return Task.FromResult(false);
        }

        // Kayıtlarını görmek, iptal etmek ve hatırlatmaları telefona almak için imzalı bağlantı
        var manage = Url("/kayitlarim?t=" + Uri.EscapeDataString(_tokens.CreateEmailToken(registration.Email)));

        return SendAsync(registration.Email, registration.FullName, subject, greeting, paragraphs, activity,
            (Url(activity.PublicPath), $"{Capitalize(activity.Noun)} sayfasını aç"),
            secondary: (manage, "Kayıtlarım: kayıtlarını gör, iptal et, hatırlatmaları telefonuna al"));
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
        string? replyTo = null)
    {
        var lines = paragraphs.Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
        var details = activity is null ? new List<string>() : Details(activity);

        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"tr\"><body style=\"margin:0;background:#F3F2EF;font-family:Arial,Helvetica,sans-serif;color:#1C1B18\">");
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
        html.Append($"<tr><td style=\"padding:16px 24px;font-size:12px;color:#605C54;border-top:1px solid #E6E4DF\">{Encode(footer ?? "Bu e-postayı Kırmızı Fil'deki kaydınla ilgili olduğu için aldın.")}</td></tr>");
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

    private static List<string> Details(ActivityInfo activity)
    {
        var details = new List<string>();

        if (activity.StartsAt is DateTime start)
        {
            details.Add(start.ToString("d MMMM yyyy, dddd HH:mm", Turkish));
        }

        if (!string.IsNullOrWhiteSpace(activity.Location))
        {
            details.Add(activity.Location);
        }

        return details;
    }

    private string Url(string path) => _options.SiteUrl.TrimEnd('/') + path;

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string Capitalize(string value) =>
        value.Length == 0 ? value : char.ToUpper(value[0], Turkish) + value[1..];
}
