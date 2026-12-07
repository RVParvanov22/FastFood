using FastFood.Data;
using FastFoodMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace FastFood.Services;

public sealed class FoodItemRepository(ApplicationDbContext context) : IFoodItemRepository
{
    public async Task<IReadOnlyList<FoodItem>> GetAllAsync(bool availableOnly, CancellationToken cancellationToken = default)
    {
        var query = context.FoodItems.AsNoTracking();
        if (availableOnly) query = query.Where(item => item.IsAvailable);
        return await query.OrderBy(item => item.Name).ToListAsync(cancellationToken);
    }

    public Task<FoodItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.FoodItems.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task AddAsync(FoodItem item, CancellationToken cancellationToken = default)
    {
        context.FoodItems.Add(item);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(FoodItem item, CancellationToken cancellationToken = default)
    {
        if (!await context.FoodItems.AnyAsync(existing => existing.Id == item.Id, cancellationToken)) return false;
        context.Entry(item).State = EntityState.Modified;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await context.FoodItems.FindAsync([id], cancellationToken);
        if (item is null) return false;
        context.FoodItems.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
