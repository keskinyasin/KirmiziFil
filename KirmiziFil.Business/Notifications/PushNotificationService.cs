using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;

namespace KirmiziFil.Business.Notifications;

public class PushNotificationService : IPushNotificationService
{
    private readonly IPushDeviceRepository _devices;
    private readonly UserManager<AppUser> _users;
    private readonly WebPushSender _sender;

    public PushNotificationService(IPushDeviceRepository devices, UserManager<AppUser> users, WebPushSender sender)
    {
        _devices = devices;
        _users = users;
        _sender = sender;
    }

    public string PublicKey => _sender.PublicKey;

    public async Task<OperationResultDto> SubscribeAsync(int userId, PushSubscribeDto dto)
    {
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

        var device = await _devices.GetByEndpointAsync(endpoint);
        var isNew = device is null;

        device ??= new PushDevice { Endpoint = endpoint };

        // Aynı tarayıcıda başka biri giriş yapmışsa cihaz yeni kullanıcıya geçer.
        device.UserId = userId;
        device.P256dh = dto.P256dh.Trim();
        device.Auth = dto.Auth.Trim();
        device.DeviceName = DeviceNameFrom(dto.UserAgent);

        if (isNew)
        {
            await _devices.AddAsync(device);
        }
        else
        {
            await _devices.SaveAsync();
        }

        return OperationResultDto.Ok(device.Id);
    }

    public async Task UnsubscribeAsync(int userId, string endpoint)
    {
        var device = await _devices.GetByEndpointAsync((endpoint ?? "").Trim());

        if (device is not null && device.UserId == userId)
        {
            await _devices.DeleteAsync(device);
        }
    }

    public async Task<IReadOnlyList<PushDeviceDto>> GetDevicesAsync(int userId)
    {
        return (await _devices.GetForUserAsync(userId))
            .Select(d => new PushDeviceDto
            {
                Id = d.Id,
                Endpoint = d.Endpoint,
                DeviceName = d.DeviceName,
                CreatedAt = d.CreatedAt,
                LastSentAt = d.LastSentAt
            })
            .ToList();
    }

    public async Task<OperationResultDto> RemoveDeviceAsync(int userId, int deviceId)
    {
        var device = await _devices.GetByIdAsync(deviceId);

        if (device is null || device.UserId != userId)
        {
            return OperationResultDto.Fail("Cihaz bulunamadı.");
        }

        await _devices.DeleteAsync(device);
        return OperationResultDto.Ok();
    }

    public async Task<int> SendToUserAsync(int userId, PushPayloadDto payload)
    {
        return await SendAsync(await _devices.GetForUserAsync(userId), payload);
    }

    public async Task SendToAdminsAsync(PushPayloadDto payload, int? exceptUserId = null)
    {
        var admins = await _users.GetUsersInRoleAsync(AppRoles.Admin);

        var ids = admins
            .Where(a => a.Id != exceptUserId)
            .Where(a => !(a.LockoutEnd.HasValue && a.LockoutEnd.Value > DateTimeOffset.Now))
            .Select(a => a.Id);

        await SendAsync(await _devices.GetForUsersAsync(ids), payload);
    }

    private async Task<int> SendAsync(List<PushDevice> devices, PushPayloadDto payload)
    {
        if (devices.Count == 0)
        {
            return 0;
        }

        var json = WebPushSender.Serialize(payload);
        var sent = 0;

        foreach (var device in devices)
        {
            switch (await _sender.SendAsync(device.Endpoint, device.P256dh, device.Auth, json))
            {
                case PushOutcome.Sent:
                    device.LastSentAt = DateTime.Now;
                    sent++;
                    break;

                case PushOutcome.Gone:
                    // Tarayıcı aboneliği bitirmiş (izin kaldırıldı, tarayıcı verileri silindi…)
                    await _devices.DeleteAsync(device);
                    break;
            }
        }

        if (sent > 0)
        {
            await _devices.SaveAsync();
        }

        return sent;
    }

    /// <summary>"Mozilla/5.0 (Linux; Android 14; …) Chrome/…" → "Android · Chrome".</summary>
    public static string DeviceNameFrom(string? userAgent)
    {
        var ua = userAgent ?? "";

        var os = ua switch
        {
            _ when ua.Contains("iPhone") => "iPhone",
            _ when ua.Contains("iPad") => "iPad",
            _ when ua.Contains("Android") => "Android",
            _ when ua.Contains("Windows") => "Windows",
            _ when ua.Contains("Mac OS X") || ua.Contains("Macintosh") => "Mac",
            _ when ua.Contains("Linux") => "Linux",
            _ => "Cihaz"
        };

        var browser = ua switch
        {
            _ when ua.Contains("Edg/") => "Edge",
            _ when ua.Contains("OPR/") => "Opera",
            _ when ua.Contains("SamsungBrowser") => "Samsung Internet",
            _ when ua.Contains("Firefox/") => "Firefox",
            _ when ua.Contains("Chrome/") => "Chrome",
            _ when ua.Contains("Safari/") => "Safari",
            _ => "Tarayıcı"
        };

        return $"{os} · {browser}";
    }
}
