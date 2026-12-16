namespace KirmiziFil.Business.Notifications;

/// <param name="ReplyTo">Yanıtların gideceği adres (örn. düzenleyenin e-postası); boşsa gönderen adres.</param>
public sealed record EmailMessage(string To, string? ToName, string Subject, string HtmlBody, string TextBody, string? ReplyTo = null);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
