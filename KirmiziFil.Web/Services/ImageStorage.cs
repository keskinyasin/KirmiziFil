namespace KirmiziFil.Web.Services;

/// <summary>
/// Panelden yüklenen görselleri wwwroot/uploads altına kaydeder.
/// Yalnızca gerçekten JPEG, PNG veya WebP olan dosyalar kabul edilir (dosyanın ilk baytlarına bakılır).
/// </summary>
public class ImageStorage
{
    public const long MaxBytes = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;

    public ImageStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <returns>Başarılıysa sitedeki adresi (örn. "/uploads/blog/2026/12/….jpg"), değilse hata mesajı.</returns>
    public async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string folder)
    {
        if (file is null || file.Length == 0)
        {
            return (null, "Bir görsel seç.");
        }

        if (file.Length > MaxBytes)
        {
            return (null, "Görsel en fazla 5 MB olabilir.");
        }

        var header = new byte[12];

        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header);

            if (read < header.Length)
            {
                return (null, "Dosya okunamadı.");
            }
        }

        var extension = DetectExtension(header);

        if (extension is null)
        {
            return (null, "Yalnızca JPG, PNG veya WebP görsel yükleyebilirsin.");
        }

        var now = DateTime.Now;
        var relativeFolder = Path.Combine("uploads", folder, now.ToString("yyyy"), now.ToString("MM"));
        var physicalFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
        Directory.CreateDirectory(physicalFolder);

        var fileName = $"{Guid.NewGuid():N}{extension}";

        await using (var target = File.Create(Path.Combine(physicalFolder, fileName)))
        {
            await file.CopyToAsync(target);
        }

        return ("/" + Path.Combine(relativeFolder, fileName).Replace('\\', '/'), null);
    }

    private static string? DetectExtension(byte[] h)
    {
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
        {
            return ".jpg";
        }

        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47)
        {
            return ".png";
        }

        // "RIFF" .... "WEBP"
        if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
            h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50)
        {
            return ".webp";
        }

        return null;
    }
}
