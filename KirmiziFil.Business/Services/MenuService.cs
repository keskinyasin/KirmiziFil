using KirmiziFil.Business.Localization;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Services;

/// <summary>Kafedeki vegan menü: başlıklar ve yemekler.</summary>
public interface IMenuService
{
    /// <summary>includeHidden false: sitede görünen başlıklar (yemeği olmayan başlık gösterilmez).</summary>
    Task<List<MenuCategoryDto>> GetAsync(bool includeHidden);

    Task<MenuCategoryDto?> GetCategoryAsync(int id);

    Task<MenuItemDto?> GetItemAsync(int id);

    Task<OperationResultDto> SaveCategoryAsync(int? id, MenuCategoryEditDto dto);

    Task<OperationResultDto> DeleteCategoryAsync(int id);

    Task<OperationResultDto> SaveItemAsync(int? id, MenuItemEditDto dto);

    Task<OperationResultDto> DeleteItemAsync(int id);

    /// <summary>"Bugün yok" / "Var".</summary>
    Task<OperationResultDto> SetAvailableAsync(int id, bool available);

    /// <summary>direction: -1 yukarı, +1 aşağı.</summary>
    Task MoveCategoryAsync(int id, int direction);

    Task MoveItemAsync(int id, int direction);

    /// <summary>Hiç başlık yoksa önerilenleri ekler (Çorbalar, Salatalar, Ana yemekler, Tatlılar, İçecekler).</summary>
    Task<int> AddSuggestedCategoriesAsync();
}

public class MenuService : IMenuService
{
    private readonly IMenuRepository _menu;

    public MenuService(IMenuRepository menu)
    {
        _menu = menu;
    }

    public async Task<List<MenuCategoryDto>> GetAsync(bool includeHidden)
    {
        var categories = await _menu.GetMenuAsync(includeHidden);

        return categories
            .Where(c => includeHidden || c.Items.Count > 0)
            .Select(ToDto)
            .ToList();
    }

    public async Task<MenuCategoryDto?> GetCategoryAsync(int id)
    {
        var category = await _menu.GetCategoryAsync(id);
        return category is null ? null : ToDto(category);
    }

    public async Task<MenuItemDto?> GetItemAsync(int id)
    {
        var item = await _menu.GetItemAsync(id);
        return item is null ? null : ToDto(item);
    }

    public async Task<OperationResultDto> SaveCategoryAsync(int? id, MenuCategoryEditDto dto)
    {
        var name = (dto.Name ?? "").Trim();

        if (name.Length == 0)
        {
            return OperationResultDto.Fail("Başlığın adını yaz.");
        }

        var category = id is int existing ? await _menu.GetCategoryAsync(existing) : new MenuCategory { SortOrder = await _menu.NextCategoryOrderAsync() };

        if (category is null)
        {
            return OperationResultDto.Fail("Başlık bulunamadı.");
        }

        category.Name = name.Length > 60 ? name[..60] : name;
        category.Note = Clean(dto.Note, 200);
        category.NameEn = Clean(dto.NameEn, 60);
        category.NoteEn = Clean(dto.NoteEn, 200);
        category.Color = MenuColors.IsValid(dto.Color) ? dto.Color : "green";
        category.IsVisible = dto.IsVisible;

        if (id is null)
        {
            _menu.Add(category);
        }

        await _menu.SaveAsync();
        return OperationResultDto.Ok(category.Id);
    }

    public async Task<OperationResultDto> DeleteCategoryAsync(int id)
    {
        var category = await _menu.GetCategoryAsync(id);

        if (category is null)
        {
            return OperationResultDto.Fail("Başlık bulunamadı.");
        }

        _menu.Remove(category);
        await _menu.SaveAsync();
        return OperationResultDto.Ok($"“{category.Name}” ve içindeki {category.Items.Count} yemek silindi.");
    }

    public async Task<OperationResultDto> SaveItemAsync(int? id, MenuItemEditDto dto)
    {
        var name = (dto.Name ?? "").Trim();

        if (name.Length == 0)
        {
            return OperationResultDto.Fail("Yemeğin adını yaz.");
        }

        if (dto.Price is < 0m or > 100000m)
        {
            return OperationResultDto.Fail("Fiyat geçerli değil.");
        }

        if (await _menu.GetCategoryAsync(dto.CategoryId) is null)
        {
            return OperationResultDto.Fail("Bir başlık seç.");
        }

        MenuItem? item;

        if (id is int existing)
        {
            item = await _menu.GetItemAsync(existing);

            if (item is null)
            {
                return OperationResultDto.Fail("Yemek bulunamadı.");
            }

            // Başka başlığa taşındıysa o başlığın sonuna
            if (item.CategoryId != dto.CategoryId)
            {
                item.SortOrder = await _menu.NextItemOrderAsync(dto.CategoryId);
            }
        }
        else
        {
            item = new MenuItem { SortOrder = await _menu.NextItemOrderAsync(dto.CategoryId) };
            _menu.Add(item);
        }

        item.CategoryId = dto.CategoryId;
        item.Name = name.Length > 100 ? name[..100] : name;
        item.Description = Clean(dto.Description, 300);
        item.Ingredients = Clean(dto.Ingredients, 300);
        item.NameEn = Clean(dto.NameEn, 100);
        item.DescriptionEn = Clean(dto.DescriptionEn, 300);
        item.IngredientsEn = Clean(dto.IngredientsEn, 300);
        item.Price = dto.Price is decimal p ? Math.Round(p, 2) : null;
        item.Tags = dto.Tags & (MenuTags)MenuTagInfo.All.Aggregate(0, (sum, t) => sum | (int)t.Tag);
        item.IsAvailable = dto.IsAvailable;
        item.UpdatedAt = DateTime.Now;

        await _menu.SaveAsync();
        return OperationResultDto.Ok(item.Id);
    }

    public async Task<OperationResultDto> DeleteItemAsync(int id)
    {
        var item = await _menu.GetItemAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Yemek bulunamadı.");
        }

        _menu.Remove(item);
        await _menu.SaveAsync();
        return OperationResultDto.Ok($"“{item.Name}” silindi.");
    }

    public async Task<OperationResultDto> SetAvailableAsync(int id, bool available)
    {
        var item = await _menu.GetItemAsync(id);

        if (item is null)
        {
            return OperationResultDto.Fail("Yemek bulunamadı.");
        }

        item.IsAvailable = available;
        item.UpdatedAt = DateTime.Now;
        await _menu.SaveAsync();

        return OperationResultDto.Ok(available ? $"“{item.Name}” yeniden menüde." : $"“{item.Name}” bugün yok olarak işaretlendi.");
    }

    public async Task MoveCategoryAsync(int id, int direction)
    {
        var categories = await _menu.GetMenuAsync(includeHidden: true);
        Swap(categories, categories.FindIndex(c => c.Id == id), direction, c => c.SortOrder, (c, v) => c.SortOrder = v);
        await _menu.SaveAsync();
    }

    public async Task MoveItemAsync(int id, int direction)
    {
        var item = await _menu.GetItemAsync(id);

        if (item is null)
        {
            return;
        }

        var siblings = (await _menu.GetMenuAsync(includeHidden: true))
            .First(c => c.Id == item.CategoryId)
            .Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();

        Swap(siblings, siblings.FindIndex(i => i.Id == id), direction, i => i.SortOrder, (i, v) => i.SortOrder = v);
        await _menu.SaveAsync();
    }

    public async Task<int> AddSuggestedCategoriesAsync()
    {
        if ((await _menu.GetMenuAsync(includeHidden: true)).Count > 0)
        {
            return 0;
        }

        var suggested = new[]
        {
            ("Çorbalar", "yellow"),
            ("Salatalar", "green"),
            ("Ana yemekler", "red"),
            ("Tatlılar", "blue"),
            ("İçecekler", "petrol")
        };

        for (var i = 0; i < suggested.Length; i++)
        {
            _menu.Add(new MenuCategory { Name = suggested[i].Item1, Color = suggested[i].Item2, SortOrder = i + 1 });
        }

        await _menu.SaveAsync();
        return suggested.Length;
    }

    /// <summary>Komşusuyla yer değiştirir; sıra numaraları baştan 1, 2, 3… diye yeniden yazılır.</summary>
    private static void Swap<T>(List<T> list, int index, int direction, Func<T, int> get, Action<T, int> set)
    {
        var other = index + Math.Sign(direction);

        if (index < 0 || other < 0 || other >= list.Count)
        {
            return;
        }

        (list[index], list[other]) = (list[other], list[index]);

        for (var i = 0; i < list.Count; i++)
        {
            set(list[i], i + 1);
        }
    }

    private static string? Clean(string? value, int max)
    {
        var text = (value ?? "").Trim();
        return text.Length == 0 ? null : text.Length > max ? text[..max] : text;
    }

    private static MenuCategoryDto ToDto(MenuCategory c) => new()
    {
        Id = c.Id,
        // Panel her zaman Türkçe çalışır; sitede EN seçiliyse İngilizcesi (yoksa Türkçesi)
        Name = ContentLang.Pick(c.Name, c.NameEn),
        Note = ContentLang.PickOptional(c.Note, c.NoteEn),
        NameEn = c.NameEn,
        NoteEn = c.NoteEn,
        Color = c.Color,
        IsVisible = c.IsVisible,
        Items = c.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(ToDto).ToList()
    };

    private static MenuItemDto ToDto(MenuItem i) => new()
    {
        Id = i.Id,
        CategoryId = i.CategoryId,
        Name = ContentLang.Pick(i.Name, i.NameEn),
        Description = ContentLang.PickOptional(i.Description, i.DescriptionEn),
        Ingredients = ContentLang.PickOptional(i.Ingredients, i.IngredientsEn),
        NameEn = i.NameEn,
        DescriptionEn = i.DescriptionEn,
        IngredientsEn = i.IngredientsEn,
        Price = i.Price,
        Tags = i.Tags,
        IsAvailable = i.IsAvailable
    };
}
