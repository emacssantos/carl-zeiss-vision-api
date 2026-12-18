using CarlZeiss.Vision.Api.BL.Abstractions;
using CarlZeiss.Vision.Api.DL.Context;
using CarlZeiss.Vision.Api.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.Api.DL.Repositories;

/// <summary>
/// Implements product-specific queries using EF Core.
/// </summary>
public sealed class ProductRepository : Repository<Product>, IProductRepository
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
    public async Task<IReadOnlyList<Product>> GetAllWithInventoryAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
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
    public async Task<IReadOnlyList<Product>> SearchByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive && product.Name.Contains(name))
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetByStockRangeAsync(int minimum, int maximum, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking()
            .Include(product => product.ProductType)
            .Include(product => product.ProductInventory)
            .Where(product => product.IsActive && product.ProductInventory.QuantityAvailable >= minimum && product.ProductInventory.QuantityAvailable <= maximum)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }
}

/// <summary>
/// Implements user-specific queries using EF Core.
/// </summary>
public sealed class UserRepository : Repository<User>, IUserRepository
{
    /// <summary>
    /// Initializes the user repository.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public UserRepository(AppDbContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    public async Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().FirstOrDefaultAsync(user => user.UserName == userName, cancellationToken);
    }
}

/// <summary>
/// Implements product-type queries using EF Core.
/// </summary>
public sealed class ProductTypeRepository : Repository<ProductType>, IProductTypeRepository
{
    /// <summary>
    /// Initializes the product-type repository.
    /// </summary>
    /// <param name="context">The scoped EF Core context.</param>
    public ProductTypeRepository(AppDbContext context)
        : base(context)
    {
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductType>> GetAllOrderedAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().OrderBy(type => type.Name).ToListAsync(cancellationToken);
    }
}