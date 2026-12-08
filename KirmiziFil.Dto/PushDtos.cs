namespace KirmiziFil.Dto;

/// <summary>Tarayıcının verdiği bildirim aboneliği.</summary>
public class PushSubscribeDto
{
    public string Endpoint { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";

    /// <summary>Tarayıcının kendini tanıttığı metin (cihaz adını çıkarmak için).</summary>
    public string? UserAgent { get; set; }
}

public class PushDeviceDto
{
    public int Id { get; set; }
    public string Endpoint { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSentAt { get; set; }
}

/// <summary>Bildirimin içeriği: başlık, metin ve tıklanınca açılacak panel adresi.</summary>
public record PushPayloadDto(string Title, string Body, string Url, string? Tag = null);
