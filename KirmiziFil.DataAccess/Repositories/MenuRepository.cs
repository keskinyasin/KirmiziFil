using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class MenuRepository : IMenuRepository
{
    private readonly AppDbContext _context;

    public MenuRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<MenuCategory>> GetMenuAsync(bool includeHidden)
    {
        return _context.MenuCategories
            .Include(c => c.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id))
            .Where(c => includeHidden || c.IsVisible)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .ToListAsync();
    }

    public Task<MenuCategory?> GetCategoryAsync(int id)
    {
        return _context.MenuCategories
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public Task<MenuItem?> GetItemAsync(int id)
    {
        return _context.MenuItems.FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<int> NextCategoryOrderAsync()
    {
        return (await _context.MenuCategories.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
    }

    public async Task<int> NextItemOrderAsync(int categoryId)
    {
        return (await _context.MenuItems.Where(i => i.CategoryId == categoryId).MaxAsync(i => (int?)i.SortOrder) ?? 0) + 1;
    }

    public void Add(MenuCategory category) => _context.MenuCategories.Add(category);

    public void Add(MenuItem item) => _context.MenuItems.Add(item);

    public void Remove(MenuCategory category) => _context.MenuCategories.Remove(category);

    public void Remove(MenuItem item) => _context.MenuItems.Remove(item);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
