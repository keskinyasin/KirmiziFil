using KirmiziFil.Dto;

namespace KirmiziFil.Business.Notifications;

/// <summary>Panel kullanıcılarının telefon ve bilgisayarlarına anlık bildirim (Web Push).</summary>
public interface IPushNotificationService
{
    /// <summary>Tarayıcının abone olurken kullandığı açık anahtar.</summary>
    string PublicKey { get; }

    Task<OperationResultDto> SubscribeAsync(int userId, PushSubscribeDto dto);

    Task UnsubscribeAsync(int userId, string endpoint);

    Task<IReadOnlyList<PushDeviceDto>> GetDevicesAsync(int userId);

    Task<OperationResultDto> RemoveDeviceAsync(int userId, int deviceId);

    /// <summary>Kullanıcının tüm cihazlarına gönderir; ulaşan cihaz sayısını döner.</summary>
    Task<int> SendToUserAsync(int userId, PushPayloadDto payload);

    /// <summary>Tüm aktif yöneticilere gönderir (exceptUserId hariç).</summary>
    Task SendToAdminsAsync(PushPayloadDto payload, int? exceptUserId = null);
}
