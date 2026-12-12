using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface IMenuRepository
{
    /// <summary>Başlıklar ve yemekleri, sırasıyla. includeHidden false: yalnızca sitede görünen başlıklar.</summary>
    Task<List<MenuCategory>> GetMenuAsync(bool includeHidden);

    Task<MenuCategory?> GetCategoryAsync(int id);

    Task<MenuItem?> GetItemAsync(int id);

    Task<int> NextCategoryOrderAsync();

    Task<int> NextItemOrderAsync(int categoryId);

    void Add(MenuCategory category);

    void Add(MenuItem item);

    void Remove(MenuCategory category);

    void Remove(MenuItem item);

    Task SaveAsync();
}
