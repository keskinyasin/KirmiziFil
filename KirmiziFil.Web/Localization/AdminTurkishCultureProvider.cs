using Microsoft.AspNetCore.Localization;

namespace KirmiziFil.Web.Localization;

/// <summary>Yönetim paneli (/admin) her zaman Türkçe; sitede seçilen dil panele yansımaz.</summary>
public sealed class AdminTurkishCultureProvider : RequestCultureProvider
{
    private static readonly Task<ProviderCultureResult?> Turkish =
        Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult("tr-TR", "tr-TR"));

    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        return httpContext.Request.Path.StartsWithSegments("/admin", StringComparison.OrdinalIgnoreCase)
            ? Turkish
            : NullProviderCultureResult;
    }
}
