using FastFoodMVC.Models;

namespace FastFood.Services;

public sealed class FoodCatalogService(IFoodItemRepository repository) : IFoodCatalogService
{
    public Task<IReadOnlyList<FoodItem>> GetAllAsync(bool availableOnly, CancellationToken cancellationToken = default) => repository.GetAllAsync(availableOnly, cancellationToken);
    public Task<FoodItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => repository.GetByIdAsync(id, cancellationToken);
    public Task AddAsync(FoodItem item, CancellationToken cancellationToken = default) => repository.AddAsync(item, cancellationToken);
    public Task<bool> UpdateAsync(FoodItem item, CancellationToken cancellationToken = default) => repository.UpdateAsync(item, cancellationToken);
    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) => repository.DeleteAsync(id, cancellationToken);
}
