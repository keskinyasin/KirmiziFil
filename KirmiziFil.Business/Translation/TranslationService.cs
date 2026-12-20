using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Translation;

/// <summary>DeepL ayarı: anahtar User Secrets'ta (geliştirme) ya da ortam değişkeninde (sunucu) DeepL__ApiKey; depoya yazılmaz.</summary>
public class DeepLOptions
{
    public string? ApiKey { get; set; }
}

public sealed record TranslationResult(bool Succeeded, IReadOnlyList<string> Texts, string? Error)
{
    public static TranslationResult Fail(string error) => new(false, Array.Empty<string>(), error);
}

/// <summary>Panelde "Türkçeden çevir": Türkçe metinleri İngilizceye çevirir (taslak; kullanıcı düzeltir).</summary>
public interface ITranslationService
{
    bool IsConfigured { get; }

    /// <param name="html">Metin HTML ise (blog içeriği) etiketler korunur.</param>
    Task<TranslationResult> ToEnglishAsync(IReadOnlyList<string> texts, bool html, CancellationToken cancellationToken = default);

    /// <summary>İngilizce değiştirilince Türkçesi de güncellensin diye: İngilizceden Türkçeye.</summary>
    Task<TranslationResult> ToTurkishAsync(IReadOnlyList<string> texts, bool html, CancellationToken cancellationToken = default);
}

public class DeepLTranslationService : ITranslationService
{
    /// <summary>Bir istekte en fazla bu kadar karakter (kotayı korumak için).</summary>
    public const int MaxCharacters = 30000;

    private readonly HttpClient _http;
    private readonly DeepLOptions _options;
    private readonly ILogger<DeepLTranslationService> _logger;

    public DeepLTranslationService(HttpClient http, IOptions<DeepLOptions> options, ILogger<DeepLTranslationService> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public Task<TranslationResult> ToEnglishAsync(IReadOnlyList<string> texts, bool html, CancellationToken cancellationToken = default) =>
        TranslateAsync(texts, html, "TR", "EN-GB", cancellationToken);

    public Task<TranslationResult> ToTurkishAsync(IReadOnlyList<string> texts, bool html, CancellationToken cancellationToken = default) =>
        TranslateAsync(texts, html, "EN", "TR", cancellationToken);

    private async Task<TranslationResult> TranslateAsync(IReadOnlyList<string> texts, bool html, string source, string target,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return TranslationResult.Fail("Çeviri servisi ayarlanmamış (DeepL anahtarı yok). İngilizcesini elle yazabilirsin.");
        }

        if (texts.Count == 0)
        {
            return new TranslationResult(true, Array.Empty<string>(), null);
        }

        if (texts.Sum(t => t?.Length ?? 0) > MaxCharacters)
        {
            return TranslationResult.Fail("Metin çok uzun; bölüm bölüm çevir.");
        }

        // Düz metinde satırlar ve paragraflar korunsun diye satır satır çevrilir (boş satırlar gönderilmez: -1)
        var parts = new List<string>();
        var shape = new List<List<int>>();

        foreach (var text in texts)
        {
            var indexes = new List<int>();
            var pieces = html ? new[] { text ?? "" } : (text ?? "").Replace("\r\n", "\n").Split('\n');

            foreach (var piece in pieces)
            {
                if (!html && piece.Trim().Length == 0)
                {
                    indexes.Add(-1);
                    continue;
                }

                indexes.Add(parts.Count);
                parts.Add(ProtectedNames.Protect(piece, html));
            }

            shape.Add(indexes);
        }

        if (parts.Count == 0)
        {
            return new TranslationResult(true, texts.Select(t => t ?? "").ToList(), null);
        }

        var key = _options.ApiKey!.Trim();
        var host = key.EndsWith(":fx", StringComparison.Ordinal) ? "https://api-free.deepl.com" : "https://api.deepl.com";

        using var request = new HttpRequestMessage(HttpMethod.Post, host + "/v2/translate")
        {
            Content = JsonContent.Create(new DeepLRequest
            {
                Text = parts,
                SourceLang = source,
                TargetLang = target,
                // Çevrilmeyecek adlar <x> ile işaretli (ProtectedNames); düz metin de XML olarak gider
                TagHandling = html ? "html" : "xml",
                IgnoreTags = new List<string> { ProtectedNames.Tag },
                PreserveFormatting = true
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", key);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("DeepL çeviri hatası: {Status}", (int)response.StatusCode);

                return TranslationResult.Fail(response.StatusCode switch
                {
                    HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized => "DeepL anahtarı geçersiz. Anahtarı kontrol et.",
                    (HttpStatusCode)456 => "DeepL çeviri kotası doldu. İngilizcesini elle yazabilirsin.",
                    HttpStatusCode.TooManyRequests => "Çok sık istek gönderildi; biraz sonra yeniden dene.",
                    _ => "Çeviri şu an yapılamadı; biraz sonra yeniden dene."
                });
            }

            var body = await response.Content.ReadFromJsonAsync<DeepLResponse>(cancellationToken: cancellationToken);
            var translated = body?.Translations?.Select(t => t.Text ?? "").ToList() ?? new List<string>();

            if (translated.Count != parts.Count)
            {
                return TranslationResult.Fail("Çeviri beklenmedik bir yanıt döndü.");
            }

            var restored = translated.Select(t => ProtectedNames.Restore(t, html)).ToList();
            var result = shape.Select(indexes => html
                ? string.Join("", indexes.Select(i => restored[i]))
                : string.Join("\n", indexes.Select(i => i < 0 ? "" : restored[i]))).ToList();
            return new TranslationResult(true, result, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "DeepL'e ulaşılamadı.");
            return TranslationResult.Fail("Çeviri servisine ulaşılamadı; internet bağlantısını kontrol et.");
        }
    }

    private sealed class DeepLRequest
    {
        [JsonPropertyName("text")]
        public List<string> Text { get; set; } = new();

        [JsonPropertyName("source_lang")]
        public string SourceLang { get; set; } = "TR";

        [JsonPropertyName("target_lang")]
        public string TargetLang { get; set; } = "EN-GB";

        [JsonPropertyName("tag_handling")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TagHandling { get; set; }

        [JsonPropertyName("ignore_tags")]
        public List<string> IgnoreTags { get; set; } = new();

        [JsonPropertyName("preserve_formatting")]
        public bool PreserveFormatting { get; set; }
    }

    private sealed class DeepLResponse
    {
        [JsonPropertyName("translations")]
        public List<DeepLTranslation>? Translations { get; set; }
    }

    private sealed class DeepLTranslation
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
