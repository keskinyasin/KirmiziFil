using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Visitors;

/// <summary>Ziyaretçilerin telefon ve bilgisayarlarına hatırlatma bildirimleri (Web Push).</summary>
public interface IVisitorPushService
{
    string PublicKey { get; }

    /// <summary>
    /// Cihazı kaydeder. verifiedEmail: "Kayıtlarım"da doğrulanmış adres (tüm kayıtları);
    /// activity: kayıt sonrası verilen izin (yalnızca o kayıt). En az biri gerekir.
    /// </summary>
    Task<OperationResultDto> SubscribeAsync(PushSubscribeDto dto, string? verifiedEmail, ActivityToken? activity);

    Task UnsubscribeAsync(string endpoint);

    /// <summary>Bu kayda bağlı cihazlara gönderir; en az bir cihaza ulaştıysa true.</summary>
    Task<bool> SendAsync(bool isEvent, int activityId, string email, PushPayloadDto payload, int timeToLiveSeconds);
}

public class VisitorPushService : IVisitorPushService
{
    private readonly IVisitorRepository _visitors;
    private readonly WebPushSender _sender;

    public VisitorPushService(IVisitorRepository visitors, WebPushSender sender)
    {
        _visitors = visitors;
        _sender = sender;
    }

    public string PublicKey => _sender.PublicKey;

    public async Task<OperationResultDto> SubscribeAsync(PushSubscribeDto dto, string? verifiedEmail, ActivityToken? activity)
    {
        if (verifiedEmail is null && activity is null)
        {
            return OperationResultDto.Fail("Hatırlatma için önce kaydını doğrulaman gerekiyor.");
        }

        var endpoint = (dto.Endpoint ?? "").Trim();

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || endpoint.Length > 800)
        {
            return OperationResultDto.Fail("Geçersiz bildirim adresi.");
        }

        if (string.IsNullOrWhiteSpace(dto.P256dh) || dto.P256dh.Length > 200 ||
            string.IsNullOrWhiteSpace(dto.Auth) || dto.Auth.Length > 100)
        {
            return OperationResultDto.Fail("Geçersiz bildirim anahtarı.");
        }

        var device = await _visitors.GetDeviceAsync(endpoint);
        var isNew = device is null;

        device ??= new VisitorDevice { Endpoint = endpoint };
        device.P256dh = dto.P256dh.Trim();
        device.Auth = dto.Auth.Trim();
        device.DeviceName = PushNotificationService.DeviceNameFrom(dto.UserAgent);

        if (verifiedEmail is not null)
        {
            device.Email = VisitorTokenService.Normalize(verifiedEmail);
        }

        if (activity is not null)
        {
            var isEvent = activity.Target == RegistrationTarget.Event;

            if (!device.Links.Any(l => l.IsEvent == isEvent && l.ActivityId == activity.ActivityId))
            {
                device.Links.Add(new VisitorDeviceLink
                {
                    IsEvent = isEvent,
                    ActivityId = activity.ActivityId,
                    Email = VisitorTokenService.Normalize(activity.Email),
                    CreatedAt = DateTime.Now
                });
            }
        }

        if (isNew)
        {
            await _visitors.AddDeviceAsync(device);
        }
        else
        {
            await _visitors.SaveAsync();
        }

        return OperationResultDto.Ok();
    }

    public async Task UnsubscribeAsync(string endpoint)
    {
        var device = await _visitors.GetDeviceAsync((endpoint ?? "").Trim());

        if (device is not null)
        {
            await _visitors.DeleteDeviceAsync(device);
        }
    }

    public async Task<bool> SendAsync(bool isEvent, int activityId, string email, PushPayloadDto payload, int timeToLiveSeconds)
    {
        var devices = await _visitors.GetDevicesForAsync(isEvent, activityId, VisitorTokenService.Normalize(email));

        if (devices.Count == 0)
        {
            return false;
        }

        var json = WebPushSender.Serialize(payload);
        var sent = false;

        foreach (var device in devices)
        {
            switch (await _sender.SendAsync(device.Endpoint, device.P256dh, device.Auth, json, timeToLiveSeconds))
            {
                case PushOutcome.Sent:
                    device.LastSentAt = DateTime.Now;
                    sent = true;
                    break;

                case PushOutcome.Gone:
                    // İzin kaldırılmış ya da uygulama silinmiş: bir dahakine e-posta gider
                    await _visitors.DeleteDeviceAsync(device);
                    break;
            }
        }

        if (sent)
        {
            await _visitors.SaveAsync();
        }

        return sent;
    }
}
