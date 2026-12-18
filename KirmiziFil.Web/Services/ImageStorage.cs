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

    /// <summary>
    /// Ziyaretçiden gelen görseli herkese açık olmayan App_Data altına kaydeder (örn. bağış fotoğrafı).
    /// Dönen yol App_Data'ya göredir ("bagis/2026/12/….jpg"); yalnızca panelden açılır.
    /// </summary>
    public async Task<(string? Path, string? Error)> SavePrivateAsync(IFormFile? file, string folder)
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
            if (await stream.ReadAsync(header) < header.Length)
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
        var relative = $"{folder}/{now:yyyy}/{now:MM}/{Guid.NewGuid():N}{extension}";
        var physical = PrivatePath(relative)!;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(physical)!);

        await using (var target = File.Create(physical))
        {
            await file.CopyToAsync(target);
        }

        return (relative, null);
    }

    /// <summary>App_Data altındaki dosyanın tam yolu; klasör dışına çıkan yol için null.</summary>
    public string? PrivatePath(string? relative)
    {
        if (string.IsNullOrWhiteSpace(relative))
        {
            return null;
        }

        var root = System.IO.Path.GetFullPath(System.IO.Path.Combine(_environment.ContentRootPath, "App_Data", "private"));
        var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, relative.Replace('/', System.IO.Path.DirectorySeparatorChar)));
        return full.StartsWith(root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>
    /// App_Data altındaki (herkese açık olmayan) bir görseli wwwroot/uploads/&lt;folder&gt; altına kopyalar,
    /// örn. ziyaretçinin gönderdiği yazının fotoğrafı blog kapağı olunca. Dosya yoksa null.
    /// </summary>
    public string? PublishPrivate(string? relative, string folder)
    {
        var source = PrivatePath(relative);

        if (source is null || !File.Exists(source))
        {
            return null;
        }

        var now = DateTime.Now;
        var relativeFolder = Path.Combine("uploads", folder, now.ToString("yyyy"), now.ToString("MM"));
        var physicalFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
        Directory.CreateDirectory(physicalFolder);

        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(source).ToLowerInvariant()}";
        File.Copy(source, Path.Combine(physicalFolder, fileName));

        return "/" + Path.Combine(relativeFolder, fileName).Replace('\\', '/');
    }

    /// <summary>Site simgesi boyutları (tarayıcıda üretilir). Hepsi PNG olmalı; dosyalar aynı adla kaydedilir (…-16.png, …-512.png).</summary>
    public static readonly string[] IconSizes = { "16", "32", "180", "192", "512", "maskable-512" };

    /// <returns>Başarılıysa 512 px'lik dosyanın adresi (…-512.png), değilse hata mesajı.</returns>
    public async Task<(string? Url, string? Error)> SaveIconSetAsync(IReadOnlyDictionary<string, IFormFile?> files, string folder)
    {
        foreach (var size in IconSizes)
        {
            if (!files.TryGetValue(size, out var file) || file is null || file.Length == 0)
            {
                return (null, "Simge boyutları üretilemedi. Sayfayı yenileyip tekrar dene.");
            }

            if (file.Length > MaxBytes)
            {
                return (null, "Görsel en fazla 5 MB olabilir.");
            }

            var header = new byte[12];
            await using var stream = file.OpenReadStream();

            if (await stream.ReadAsync(header) < header.Length || DetectExtension(header) != ".png")
            {
                return (null, "Simge dosyaları PNG olmalı.");
            }
        }

        var now = DateTime.Now;
        var relativeFolder = Path.Combine("uploads", folder, now.ToString("yyyy"), now.ToString("MM"));
        var physicalFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
        Directory.CreateDirectory(physicalFolder);

        var name = Guid.NewGuid().ToString("N");

        foreach (var size in IconSizes)
        {
            await using var target = File.Create(Path.Combine(physicalFolder, $"{name}-{size}.png"));
            await files[size]!.CopyToAsync(target);
        }

        return ("/" + Path.Combine(relativeFolder, $"{name}-512.png").Replace('\\', '/'), null);
    }

    /// <summary>
    /// Yüklenmiş bir görseli siler (site simgesinde diğer boyutlarıyla birlikte).
    /// Yalnızca uploads/&lt;folder&gt; altındaki dosyalara dokunur; varsayılan görseller (/images, /icons) silinmez.
    /// </summary>
    public void DeleteUpload(string? url, string folder)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith($"/uploads/{folder}/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var root = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "uploads", folder));
        var full = Path.GetFullPath(Path.Combine(_environment.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (full.EndsWith("-512.png", StringComparison.OrdinalIgnoreCase))
            {
                var stem = full[..^"512.png".Length];

                foreach (var size in IconSizes)
                {
                    File.Delete(stem + size + ".png");
                }

                return;
            }

            File.Delete(full);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Dosya kullanımdaysa kalsın; site artık ona bağlanmıyor
        }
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
