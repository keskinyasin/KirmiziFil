using System.Text;

namespace KirmiziFil.Business.Content;

/// <summary>Türkçe başlıktan adres parçası üretir: "Çaydanlığı Nasıl Onardık?" → "caydanligi-nasil-onardik"</summary>
public static class SlugGenerator
{
    public const int MaxLength = 200;

    public static string From(string text)
    {
        var builder = new StringBuilder(text.Length);
        var lastWasDash = true;

        foreach (var c in text.Trim())
        {
            var mapped = c switch
            {
                'ç' or 'Ç' => 'c',
                'ğ' or 'Ğ' => 'g',
                'ı' or 'I' or 'İ' or 'i' => 'i',
                'ö' or 'Ö' => 'o',
                'ş' or 'Ş' => 's',
                'ü' or 'Ü' => 'u',
                'â' or 'Â' => 'a',
                'î' or 'Î' => 'i',
                'û' or 'Û' => 'u',
                _ => char.ToLowerInvariant(c)
            };

            if (mapped is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(mapped);
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');

        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].TrimEnd('-');
        }

        return slug;
    }
}
