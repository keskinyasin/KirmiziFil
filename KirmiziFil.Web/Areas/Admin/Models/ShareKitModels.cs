using KirmiziFil.Dto;

namespace KirmiziFil.Web.Areas.Admin.Models;

public class ShareKitPageViewModel
{
    public ShareKitDto Kit { get; set; } = new();

    /// <summary>Düzenleme sayfasının adresi (geri dönüş için).</summary>
    public string EditUrl { get; set; } = "";

    /// <summary>Sitenin alan adı, görselin altında yazar (örn. kirmizifil.com).</summary>
    public string Domain { get; set; } = "";
}
