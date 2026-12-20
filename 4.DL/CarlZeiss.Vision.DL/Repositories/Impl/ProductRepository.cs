using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Criteria;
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
    public async Task<IReadOnlyList<Product>> FindByCriteriaAsync(
        ProductCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        IQueryable<Product> query = DbSet;
        if (!criteria.TrackChanges)
        {
            query = query.AsNoTracking();
        }

        if (criteria.IncludeProductType)
        {
            query = query.Include(product => product.ProductType);
        }

        if (criteria.IncludeProductInventory)
        {
            query = query.Include(product => product.ProductInventory);
        }

        if (criteria.Id.HasValue)
        {
            query = query.Where(product => product.Id == criteria.Id.Value);
        }

        if (criteria.Ids is { Length: > 0 })
        {
            query = query.Where(product => criteria.Ids.Contains(product.Id));
        }

        if (criteria.Name is not null)
        {
            query = query.Where(product => product.Name == criteria.Name);
        }

        if (criteria.NameContains is not null)
        {
            query = query.Where(product => product.Name.Contains(criteria.NameContains));
        }

        if (criteria.Description is not null)
        {
            query = query.Where(product => product.Description == criteria.Description);
        }

        if (criteria.Price.HasValue)
        {
            query = query.Where(product => product.Price == criteria.Price.Value);
        }

        if (criteria.MinimumPrice.HasValue)
        {
            query = query.Where(product => product.Price >= criteria.MinimumPrice.Value);
        }

        if (criteria.MaximumPrice.HasValue)
        {
            query = query.Where(product => product.Price <= criteria.MaximumPrice.Value);
        }

        if (criteria.ProductTypeId.HasValue)
        {
            query = query.Where(product => product.ProductTypeId == criteria.ProductTypeId.Value);
        }

        if (criteria.IsActive.HasValue)
        {
            query = query.Where(product => product.IsActive == criteria.IsActive.Value);
        }

        if (criteria.CreatedAt.HasValue)
        {
            query = query.Where(product => product.CreatedAt == criteria.CreatedAt.Value);
        }

        if (criteria.UpdatedAt.HasValue)
        {
            query = query.Where(product => product.UpdatedAt == criteria.UpdatedAt.Value);
        }

        if (criteria.MinimumStock.HasValue)
        {
            query = query.Where(product => product.ProductInventory.QuantityAvailable >= criteria.MinimumStock.Value);
        }

        if (criteria.MaximumStock.HasValue)
        {
            query = query.Where(product => product.ProductInventory.QuantityAvailable <= criteria.MaximumStock.Value);
        }

        return await query
            .OrderBy(product => product.Name)
            .Skip(checked(criteria.PageIndex * criteria.PageSize))
            .Take(criteria.PageSize)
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
}