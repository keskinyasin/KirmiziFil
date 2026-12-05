namespace KirmiziFil.Business.Content;

/// <summary>Düzenlenebilir bir metnin tanımı: anahtarı, admin panelindeki adı ve varsayılan değeri.</summary>
public sealed record SiteContentDefinition(
    string Key,
    string Group,
    string Label,
    string DefaultValue,
    bool Multiline = false);
