using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.DL.Repositories.Impl;

/// <summary>
/// Implements product-specific queries and inventory operations using EF Core.
/// </summary>
public sealed class ProductRepository : GenericRepository<Product>, IProductRepository
{
    /// <summary>
    /// Initializes the product repository.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public ProductRepository(AppDbContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    public Product CreateProduct(string name, string? description, decimal price, int productTypeId, ProductInventory productInventory)
    {
        return new Product
        {
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Price = price,
            ProductTypeId = productTypeId,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            ProductInventory = productInventory
        };
    }

    /// <inheritdoc />
    public void UpdateDetails(Product product, string name, string? description, decimal price, int productTypeId)
    {
        ArgumentNullException.ThrowIfNull(product);

        product.Name = name.Trim();
        product.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        product.Price = price;
        product.ProductTypeId = productTypeId;
        product.UpdatedAt = DateTime.UtcNow;
    }

    /// <inheritdoc />
    public void Deactivate(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
    }

    /// <inheritdoc />
    public ProductInventory CreateInitialInventory(int initialQuantity)
    {
        if (initialQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialQuantity), "Initial stock cannot be negative.");
        }

        return new ProductInventory
        {
            QuantityAvailable = initialQuantity,
            LastUpdatedAt = DateTime.UtcNow
        };
    }

    /// <inheritdoc />
    public void IncrementStock(ProductInventory inventory, int quantity)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        if (quantity > int.MaxValue - inventory.QuantityAvailable)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Stock quantity exceeds the supported maximum.");
        }

        inventory.QuantityAvailable = checked(inventory.QuantityAvailable + quantity);
        inventory.LastUpdatedAt = DateTime.UtcNow;
    }

    /// <inheritdoc />
    public void DecrementStock(ProductInventory inventory, int quantity)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        if (quantity > inventory.QuantityAvailable)
        {
            throw new InvalidOperationException("Insufficient stock.");
        }

        inventory.QuantityAvailable -= quantity;
        inventory.LastUpdatedAt = DateTime.UtcNow;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetAllWithInventoryAsync(
        int pageIndex,
        int pageSize,
        int[]? ids,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive)
            .AsQueryable();
        if (ids is { Length: > 0 })
        {
            query = query.Where(product => ids.Contains(product.Id));
        }

        return await query
            .OrderBy(product => product.Name)
            .Skip(checked(pageIndex * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Product?> GetByIdWithInventoryAsync(int id, bool trackChanges, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive && product.Id == id);
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> NameExistsAsync(string name, int? excludingProductId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().AnyAsync(
            product => product.IsActive && product.Name == name && (!excludingProductId.HasValue || product.Id != excludingProductId.Value),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> SearchByNameAsync(
        string name,
        int pageIndex,
        int pageSize,
        int[]? ids,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive && product.Name.Contains(name))
            .AsQueryable();
        if (ids is { Length: > 0 })
        {
            query = query.Where(product => ids.Contains(product.Id));
        }

        return await query
            .OrderBy(product => product.Name)
            .Skip(checked(pageIndex * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetByStockRangeAsync(
        int minimum,
        int maximum,
        int pageIndex,
        int pageSize,
        int[]? ids,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive && product.ProductInventory.QuantityAvailable >= minimum && product.ProductInventory.QuantityAvailable <= maximum)
            .AsQueryable();
        if (ids is { Length: > 0 })
        {
            query = query.Where(product => ids.Contains(product.Id));
        }

        return await query
            .OrderBy(product => product.Name)
            .Skip(checked(pageIndex * pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}