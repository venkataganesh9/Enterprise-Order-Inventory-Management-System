using OrderInventory.Application.DTOs;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Application.Services;

public interface IProductService
{
    Task<List<ProductListItem>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<int> CreateAsync(ProductInput input, CancellationToken ct = default);
    Task<bool> UpdateAsync(int id, ProductInput input, CancellationToken ct = default);
    Task<bool> ToggleActiveAsync(int id, CancellationToken ct = default);
}
