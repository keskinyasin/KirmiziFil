using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class NotificationsPageViewModel
{
    public string PublicKey { get; set; } = "";
    public IReadOnlyList<PushDeviceDto> Devices { get; set; } = Array.Empty<PushDeviceDto>();
    public IReadOnlyList<NotificationPreferenceDto> Preferences { get; set; } = Array.Empty<NotificationPreferenceDto>();
}

public class NotificationListViewModel
{
    public IReadOnlyList<AppNotificationDto> Items { get; set; } = Array.Empty<AppNotificationDto>();
    public int UnreadCount => Items.Count(i => !i.IsRead);
}
