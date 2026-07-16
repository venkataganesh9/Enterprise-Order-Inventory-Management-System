using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly IAppDbContext _context;

    public ProductService(IAppDbContext context) => _context = context;

    public async Task<List<ProductListItem>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var query = _context.Products.Include(p => p.Category).AsNoTracking().AsQueryable();
        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductListItem(
                p.Id,
                p.Sku,
                p.Name,
                p.Category.Name,
                p.UnitPrice,
                p.ReorderLevel,
                p.InventoryItems.Sum(i => (int?)i.QuantityOnHand) ?? 0,
                p.IsActive))
            .ToListAsync(ct);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _context.Products
            .Include(p => p.Category)
            .Include(p => p.UnitOfMeasure)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<int> CreateAsync(ProductInput input, CancellationToken ct = default)
    {
        var product = new Product
        {
            Sku = input.Sku,
            Name = input.Name,
            Description = input.Description,
            CategoryId = input.CategoryId,
            UnitOfMeasureId = input.UnitOfMeasureId,
            UnitPrice = input.UnitPrice,
            UnitCost = input.UnitCost,
            ReorderLevel = input.ReorderLevel,
            ReorderQuantity = input.ReorderQuantity,
            IsActive = input.IsActive
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync(ct);
        return product.Id;
    }

    public async Task<bool> UpdateAsync(int id, ProductInput input, CancellationToken ct = default)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return false;

        product.Sku = input.Sku;
        product.Name = input.Name;
        product.Description = input.Description;
        product.CategoryId = input.CategoryId;
        product.UnitOfMeasureId = input.UnitOfMeasureId;
        product.UnitPrice = input.UnitPrice;
        product.UnitCost = input.UnitCost;
        product.ReorderLevel = input.ReorderLevel;
        product.ReorderQuantity = input.ReorderQuantity;
        product.IsActive = input.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ToggleActiveAsync(int id, CancellationToken ct = default)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return false;

        product.IsActive = !product.IsActive;
        product.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
