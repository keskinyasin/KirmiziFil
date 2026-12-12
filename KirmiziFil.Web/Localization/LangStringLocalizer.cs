using Microsoft.Extensions.Localization;

namespace KirmiziFil.Web.Localization;

/// <summary>
/// Form doğrulama mesajlarını ([Required(ErrorMessage = "…")]) seçili dile çevirir:
/// Türkçe mesaj anahtardır, Resources/en.json'da karşılığı varsa İngilizcesi gösterilir.
/// </summary>
public sealed class LangStringLocalizer : IStringLocalizer
{
    private readonly Lang _lang;

    public LangStringLocalizer(Lang lang)
    {
        _lang = lang;
    }

    public LocalizedString this[string name] => new(name, _lang[name], resourceNotFound: !_lang.Has(name));

    public LocalizedString this[string name, params object[] arguments] =>
        new(name, string.Format(_lang.Culture, _lang[name], arguments), resourceNotFound: !_lang.Has(name));

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}

public sealed class LangStringLocalizerFactory : IStringLocalizerFactory
{
    private readonly LangStringLocalizer _localizer;

    public LangStringLocalizerFactory(Lang lang)
    {
        _localizer = new LangStringLocalizer(lang);
    }

    public IStringLocalizer Create(Type resourceSource) => _localizer;

    public IStringLocalizer Create(string baseName, string location) => _localizer;
}
