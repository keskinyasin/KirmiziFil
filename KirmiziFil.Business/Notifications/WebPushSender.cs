using System.Net;
using System.Text.Json;
using KirmiziFil.Dto;
using Lib.Net.Http.WebPush;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Notifications;

public enum PushOutcome
{
    Sent,

    /// <summary>Tarayıcı aboneliği bitirmiş (izin kaldırıldı, uygulama silindi…): cihaz silinmeli.</summary>
    Gone,

    Failed
}

/// <summary>Tek bir aboneliğe Web Push gönderir (panel ve ziyaretçi bildirimleri ortak).</summary>
public class WebPushSender
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly VapidKeyProvider _keys;
    private readonly PushServiceClient _client;
    private readonly ILogger<WebPushSender> _logger;

    public WebPushSender(VapidKeyProvider keys, PushServiceClient client, ILogger<WebPushSender> logger)
    {
        _keys = keys;
        _client = client;
        _logger = logger;
    }

    public string PublicKey => _keys.PublicKey;

    public static string Serialize(PushPayloadDto payload) => JsonSerializer.Serialize(new
    {
        title = payload.Title,
        body = payload.Body,
        url = payload.Url,
        tag = payload.Tag
    }, Json);

    /// <param name="timeToLive">Cihaz kapalıysa bildirim servisinin bekleteceği süre (saniye).</param>
    public async Task<PushOutcome> SendAsync(string endpoint, string p256dh, string auth, string json, int timeToLive = 60 * 60 * 24)
    {
        var subscription = new PushSubscription
        {
            Endpoint = endpoint,
            Keys = new Dictionary<string, string>
            {
                ["p256dh"] = p256dh,
                ["auth"] = auth
            }
        };

        try
        {
            var message = new PushMessage(json) { TimeToLive = timeToLive };
            await _client.RequestPushMessageDeliveryAsync(subscription, message, _keys.Authentication);
            return PushOutcome.Sent;
        }
        catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return PushOutcome.Gone;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Bildirim gönderilemedi ({Endpoint}).", endpoint.Length > 60 ? endpoint[..60] : endpoint);
            return PushOutcome.Failed;
        }
    }
}
