using FastFoodMVC.Models;

namespace FastFood.Services;

public interface IFoodItemRepository
{
    Task<IReadOnlyList<FoodItem>> GetAllAsync(bool availableOnly, CancellationToken cancellationToken = default);
    Task<FoodItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(FoodItem item, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(FoodItem item, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
