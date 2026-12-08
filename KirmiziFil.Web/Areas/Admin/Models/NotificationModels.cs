using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class NotificationsPageViewModel
{
    public string PublicKey { get; set; } = "";
    public IReadOnlyList<PushDeviceDto> Devices { get; set; } = Array.Empty<PushDeviceDto>();
}
