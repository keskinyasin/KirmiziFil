using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// .NET'in yerleşik SMTP istemcisiyle gönderir. "Pickup" modunda ağa çıkmaz,
/// her e-postayı klasöre .eml dosyası olarak yazar (geliştirme ve test için).
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public SmtpEmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        using var mail = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName, Encoding.UTF8),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            Body = message.TextBody,
            IsBodyHtml = false
        };

        mail.To.Add(new MailAddress(message.To, message.ToName ?? "", Encoding.UTF8));

        if (!string.IsNullOrWhiteSpace(message.ReplyTo))
        {
            mail.ReplyToList.Add(new MailAddress(message.ReplyTo));
        }
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            message.HtmlBody, Encoding.UTF8, MediaTypeNames.Text.Html));

        using var client = CreateClient();
        await client.SendMailAsync(mail, cancellationToken);
    }

    private SmtpClient CreateClient()
    {
        if (string.Equals(_options.Mode, "Smtp", StringComparison.OrdinalIgnoreCase))
        {
            return new SmtpClient(_options.Smtp.Host, _options.Smtp.Port)
            {
                EnableSsl = _options.Smtp.EnableSsl,
                Credentials = new NetworkCredential(_options.Smtp.UserName, _options.Smtp.Password)
            };
        }

        var directory = string.IsNullOrWhiteSpace(_options.PickupDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "emails")
            : _options.PickupDirectory;

        Directory.CreateDirectory(directory);

        return new SmtpClient
        {
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = directory
        };
    }
}
