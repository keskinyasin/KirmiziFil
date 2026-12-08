using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Sitenin bildirim anahtar çifti (VAPID). Ayarlarda yoksa bir kez üretip dosyaya yazar.
/// Anahtar değişirse kayıtlı cihazlar geçersiz olur; bu yüzden dosya silinmemeli.
/// </summary>
public class VapidKeyProvider
{
    private readonly PushOptions _options;
    private readonly object _lock = new();
    private (string Public, string Private)? _keys;
    private VapidAuthentication? _authentication;

    public VapidKeyProvider(IOptions<PushOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>Tarayıcıya verilen açık anahtar (base64url).</summary>
    public string PublicKey => Keys.Public;

    public VapidAuthentication Authentication
    {
        get
        {
            lock (_lock)
            {
                return _authentication ??= new VapidAuthentication(Keys.Public, Keys.Private)
                {
                    Subject = _options.Subject
                };
            }
        }
    }

    private (string Public, string Private) Keys
    {
        get
        {
            lock (_lock)
            {
                return _keys ??= Load();
            }
        }
    }

    private (string, string) Load()
    {
        if (!string.IsNullOrWhiteSpace(_options.PublicKey) && !string.IsNullOrWhiteSpace(_options.PrivateKey))
        {
            return (_options.PublicKey.Trim(), _options.PrivateKey.Trim());
        }

        var file = _options.KeyFile ?? throw new InvalidOperationException("Push:KeyFile ayarlanmamış.");

        if (File.Exists(file))
        {
            var saved = JsonSerializer.Deserialize<KeyFileModel>(File.ReadAllText(file));

            if (!string.IsNullOrWhiteSpace(saved?.PublicKey) && !string.IsNullOrWhiteSpace(saved.PrivateKey))
            {
                return (saved.PublicKey, saved.PrivateKey);
            }
        }

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = ecdsa.ExportParameters(includePrivateParameters: true);

        // Açık anahtar: sıkıştırılmamış nokta (0x04 + X + Y), 65 bayt
        var publicBytes = new byte[65];
        publicBytes[0] = 0x04;
        parameters.Q.X!.CopyTo(publicBytes, 1);
        parameters.Q.Y!.CopyTo(publicBytes, 33);

        var model = new KeyFileModel
        {
            PublicKey = Base64Url.EncodeToString(publicBytes),
            PrivateKey = Base64Url.EncodeToString(parameters.D!)
        };

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }));

        return (model.PublicKey, model.PrivateKey);
    }

    private sealed class KeyFileModel
    {
        public string PublicKey { get; set; } = "";
        public string PrivateKey { get; set; } = "";
    }
}
