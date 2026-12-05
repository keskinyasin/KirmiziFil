using System.Security.Cryptography;
using System.Text;

namespace KirmiziFil.Business.Analytics;

/// <summary>
/// Ziyaretçiyi kişisel veri saklamadan saymak için günlük anonim özet üretir.
/// Anahtar her gün rastgele yenilenir ve yalnızca bellekte durur; böylece
/// özet geriye doğru IP adresine çevrilemez ve günler arasında eşleştirilemez.
/// (Uygulama gün içinde yeniden başlarsa o gün bazı ziyaretçiler iki kez sayılabilir.)
/// </summary>
public class VisitorHasher
{
    private readonly object _lock = new();
    private DateOnly _saltDate;
    private byte[] _salt = Array.Empty<byte>();

    public string Hash(string? ipAddress, string? userAgent)
    {
        var salt = GetTodaysSalt();
        var input = Encoding.UTF8.GetBytes($"{ipAddress}|{userAgent}");

        return Convert.ToHexStringLower(HMACSHA256.HashData(salt, input));
    }

    private byte[] GetTodaysSalt()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        lock (_lock)
        {
            if (_saltDate != today)
            {
                _salt = RandomNumberGenerator.GetBytes(32);
                _saltDate = today;
            }

            return _salt;
        }
    }
}
