using KirmiziFil.Business.Content;
using KirmiziFil.Business.Localization;
using KirmiziFil.Business.Notifications;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>İkinci el: vitrin ürünleri (satış mekânda) ve bağış başvuruları.</summary>
public interface ISecondHandService
{
    IReadOnlyList<string> DefaultCategories { get; }
    IReadOnlyList<string> Conditions { get; }
    IReadOnlyList<string> DonationKinds { get; }

    /// <summary>Sitede satılan ürün bu kadar gün "Satıldı" olarak görünür.</summary>
    int SoldVisibleDays { get; }

    Task<List<SecondHandItemDto>> GetVisibleAsync();

    Task<List<SecondHandItemDto>> GetAllAsync();

    Task<SecondHandItemDto?> GetAsync(int id);

    /// <summary>Hazır kategoriler ve kullanılmış olanlar.</summary>
    Task<List<string>> GetCategoriesAsync();

    Task<OperationResultDto> SaveAsync(int? id, SecondHandItemEditDto dto, int userId);

    Task<OperationResultDto> SetStatusAsync(int id, SecondHandStatus status);

    Task<OperationResultDto> DeleteAsync(int id);

    Task CreateDonationAsync(SecondHandDonationCreateDto dto);

    Task<List<SecondHandDonationDto>> GetDonationsAsync(DonationStatus? status);

    Task<SecondHandDonationDto?> GetDonationAsync(int id);

    Task<Dictionary<DonationStatus, int>> CountDonationsAsync();

    Task<OperationResultDto> UpdateDonationAsync(int id, DonationStatus status, string? note);

    /// <summary>Kişisel veriyi tamamen siler (fotoğraf yolunu döner; dosyayı Web katmanı siler).</summary>
    Task<(OperationResultDto Result, string? PhotoPath)> DeleteDonationAsync(int id);
}

public class SecondHandService : ISecondHandService
{
    private static readonly string[] Categories =
        ["Kıyafet", "Ayakkabı ve çanta", "Aksesuar", "Ev eşyası", "Mutfak", "Kitap", "Oyuncak", "Elektronik", "Mobilya", "Diğer"];

    private static readonly string[] ConditionList = ["Yeni gibi", "Az kullanılmış", "Kullanılmış", "Onarım gerekiyor"];

    private static readonly string[] Kinds = ["Kıyafet", "Ayakkabı ve çanta", "Ev eşyası", "Kitap", "Oyuncak", "Elektronik", "Mobilya", "Diğer"];

    private readonly ISecondHandRepository _repository;
    private readonly INotificationCenter _center;

    public SecondHandService(ISecondHandRepository repository, INotificationCenter center)
    {
        _repository = repository;
        _center = center;
    }

    public IReadOnlyList<string> DefaultCategories => Categories;
    public IReadOnlyList<string> Conditions => ConditionList;
    public IReadOnlyList<string> DonationKinds => Kinds;
    public int SoldVisibleDays => 14;

    // ---------------- Vitrin ----------------

    public async Task<List<SecondHandItemDto>> GetVisibleAsync()
    {
        var items = await _repository.GetVisibleAsync(DateTime.Now.AddDays(-SoldVisibleDays));
        return items.Select(i => ToDto(i, site: true)).ToList();
    }

    public async Task<List<SecondHandItemDto>> GetAllAsync()
    {
        return (await _repository.GetAllAsync()).Select(i => ToDto(i, site: false)).ToList();
    }

    public async Task<SecondHandItemDto?> GetAsync(int id)
    {
        var item = await _repository.GetAsync(id);
        return item is null ? null : ToDto(item, site: false);
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        var used = await _repository.GetCategoriesAsync();
        return Categories.Concat(used.Where(u => !Categories.Contains(u, StringComparer.CurrentCultureIgnoreCase)).OrderBy(u => u)).ToList();
    }

    public async Task<OperationResultDto> SaveAsync(int? id, SecondHandItemEditDto dto, int userId)
    {
        var title = (dto.Title ?? "").Trim();
        var category = (dto.Category ?? "").Trim();

        if (title.Length == 0)
        {
            return OperationResultDto.Fail("Ürünün adını yaz.");
        }

        if (category.Length == 0)
        {
            return OperationResultDto.Fail("Bir kategori seç.");
        }

        if (dto.Price is < 0 or > 1_000_000)
        {
            return OperationResultDto.Fail("Fiyat geçerli değil.");
        }

        SecondHandItem item;

        if (id is int itemId)
        {
            var found = await _repository.GetAsync(itemId);

            if (found is null)
            {
                return OperationResultDto.Fail("Ürün bulunamadı.");
            }

            item = found;
            item.UpdatedAt = DateTime.Now;
        }
        else
        {
            item = new SecondHandItem { CreatedByUserId = userId };
            _repository.Add(item);
        }

        item.Title = Clip(title, 120)!;
        item.TitleEn = Clip(dto.TitleEn, 120);
        item.Description = Clip(dto.Description, 1000);
        item.DescriptionEn = Clip(dto.DescriptionEn, 1000);
        item.Category = Clip(category, 60)!;
        item.Size = Clip(dto.Size, 40);
        item.Condition = Clip(dto.Condition, 40);
        item.Price = dto.Price is decimal p ? Math.Round(p, 2) : null;
        item.AdminNote = Clip(dto.AdminNote, 500);
        CoverImage.Apply(item, dto.ImageUrl, dto.ImageContain, dto.ImageFocus);
        ApplyStatus(item, dto.Status);

        await _repository.SaveAsync();
        return new OperationResultDto { Succeeded = true, Id = item.Id, Message = $"“{item.Title}” kaydedildi." };
    }

    public async Task<OperationResultDto> SetStatusAsync(int id, SecondHandStatus status)
    {
        var item = await _repository.GetAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Ürün bulunamadı.");
        }

        ApplyStatus(item, status);
        item.UpdatedAt = DateTime.Now;
        await _repository.SaveAsync();

        var message = status switch
        {
            SecondHandStatus.Reserved => $"“{item.Title}” ayırtıldı olarak işaretlendi.",
            SecondHandStatus.Sold => $"“{item.Title}” satıldı. Kasaya girmeyi unutma.",
            SecondHandStatus.Hidden => $"“{item.Title}” sitede gizlendi.",
            _ => $"“{item.Title}” yeniden satışta."
        };

        return OperationResultDto.Ok(message);
    }

    public async Task<OperationResultDto> DeleteAsync(int id)
    {
        var item = await _repository.GetAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Ürün bulunamadı.");
        }

        _repository.Remove(item);
        await _repository.SaveAsync();
        return OperationResultDto.Ok($"“{item.Title}” silindi.");
    }

    private static void ApplyStatus(SecondHandItem item, SecondHandStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            status = SecondHandStatus.Available;
        }

        if (status == SecondHandStatus.Reserved && item.Status != SecondHandStatus.Reserved)
        {
            item.ReservedAt = DateTime.Now;
        }

        if (status == SecondHandStatus.Sold && item.Status != SecondHandStatus.Sold)
        {
            item.SoldAt = DateTime.Now;
        }

        if (status == SecondHandStatus.Available)
        {
            item.ReservedAt = null;
            item.SoldAt = null;
        }

        item.Status = status;
    }

    // ---------------- Bağışlar ----------------

    public async Task CreateDonationAsync(SecondHandDonationCreateDto dto)
    {
        var donation = new SecondHandDonation
        {
            FullName = Clip(dto.FullName, 100) ?? "",
            Phone = Clip(dto.Phone, 20),
            Email = Clip(dto.Email, 150),
            ItemKind = Kinds.Contains(dto.ItemKind) ? dto.ItemKind : "Diğer",
            Description = Clip(dto.Description, 1000) ?? "",
            PhotoPath = Clip(dto.PhotoPath, 200),
            ConsentGivenAt = DateTime.Now
        };

        _repository.Add(donation);
        await _repository.SaveAsync();

        await _center.NotifyAsync(NotificationRequests.NewDonation(donation.Id, donation.FullName, donation.ItemKind, donation.Description));
    }

    public async Task<List<SecondHandDonationDto>> GetDonationsAsync(DonationStatus? status)
    {
        return (await _repository.GetDonationsAsync(status)).Select(ToDto).ToList();
    }

    public async Task<SecondHandDonationDto?> GetDonationAsync(int id)
    {
        var donation = await _repository.GetDonationAsync(id);
        return donation is null ? null : ToDto(donation);
    }

    public Task<Dictionary<DonationStatus, int>> CountDonationsAsync() => _repository.CountDonationsAsync();

    public async Task<OperationResultDto> UpdateDonationAsync(int id, DonationStatus status, string? note)
    {
        var donation = await _repository.GetDonationAsync(id);

        if (donation is null)
        {
            return OperationResultDto.Fail("Başvuru bulunamadı.");
        }

        donation.Status = Enum.IsDefined(status) ? status : donation.Status;
        donation.AdminNote = Clip(note, 1000);
        donation.UpdatedAt = DateTime.Now;
        await _repository.SaveAsync();

        return OperationResultDto.Ok("Başvuru güncellendi.");
    }

    public async Task<(OperationResultDto Result, string? PhotoPath)> DeleteDonationAsync(int id)
    {
        var donation = await _repository.GetDonationAsync(id);

        if (donation is null)
        {
            return (OperationResultDto.Fail("Başvuru bulunamadı."), null);
        }

        var photo = donation.PhotoPath;
        _repository.Remove(donation);
        await _repository.SaveAsync();

        return (OperationResultDto.Ok("Başvuru ve kişisel bilgileri silindi."), photo);
    }

    // ---------------- Yardımcılar ----------------

    private static SecondHandItemDto ToDto(SecondHandItem i, bool site) => new()
    {
        Id = i.Id,
        Title = site ? ContentLang.Pick(i.Title, i.TitleEn) : i.Title,
        Description = site ? ContentLang.PickOptional(i.Description, i.DescriptionEn) : i.Description,
        TitleEn = i.TitleEn,
        DescriptionEn = i.DescriptionEn,
        Category = i.Category,
        Size = i.Size,
        Condition = i.Condition,
        Price = i.Price,
        Status = i.Status,
        CreatedAt = i.CreatedAt,
        ReservedAt = i.ReservedAt,
        SoldAt = i.SoldAt,
        AdminNote = site ? null : i.AdminNote,
        ImageUrl = i.ImageUrl,
        ImageContain = i.ImageContain,
        ImageFocus = i.ImageFocus,
        IsTurkishOnly = site && ContentLang.IsMissing(i.TitleEn)
    };

    private static SecondHandDonationDto ToDto(SecondHandDonation d) => new()
    {
        Id = d.Id,
        CreatedAt = d.CreatedAt,
        FullName = d.FullName,
        Phone = d.Phone,
        Email = d.Email,
        ItemKind = d.ItemKind,
        Description = d.Description,
        PhotoPath = d.PhotoPath,
        Status = d.Status,
        AdminNote = d.AdminNote,
        UpdatedAt = d.UpdatedAt
    };

    private static string? Clip(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length == 0 ? null : text.Length > max ? text[..max] : text;
    }
}
