using CarlZeiss.Vision.Api.DL.Context;
using CarlZeiss.Vision.Api.DM.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.Api.DL.Repositories;

/// <summary>
/// Defines product-specific persistence operations.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    /// <summary>
    /// Gets all active products with inventory and type, without change tracking.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Active products ordered by name.</returns>
    Task<IReadOnlyList<Product>> GetAllWithInventoryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an active product with inventory and type for reading or updating.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="trackChanges">Whether the returned graph should be tracked by EF Core.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The product, or <see langword="null"/> when it was not found.</returns>
    Task<Product?> GetByIdWithInventoryAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether an active product already uses a name.
    /// </summary>
    /// <param name="name">The product name to check.</param>
    /// <param name="excludingProductId">An optional product identifier to exclude during updates.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><see langword="true"/> when the name is already used; otherwise <see langword="false"/>.</returns>
    Task<bool> NameExistsAsync(string name, int? excludingProductId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches active products whose names contain the supplied partial text.
    /// </summary>
    /// <param name="name">The partial name text.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Matching active products ordered by name.</returns>
    Task<IReadOnlyList<Product>> SearchByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets active products whose available stock is within an inclusive range.
    /// </summary>
    /// <param name="minimum">The inclusive minimum stock.</param>
    /// <param name="maximum">The inclusive maximum stock.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Products in the stock range ordered by name.</returns>
    Task<IReadOnlyList<Product>> GetByStockRangeAsync(int minimum, int maximum, CancellationToken cancellationToken = default);
}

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
/// Defines user-specific persistence operations.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>
    /// Gets a user by username without change tracking.
    /// </summary>
    /// <param name="userName">The username to find.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The user, or <see langword="null"/> when it was not found.</returns>
    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);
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
/// Defines product-type persistence operations.
/// </summary>
public interface IProductTypeRepository : IRepository<ProductType>
{
    /// <summary>
    /// Gets all product types ordered by name without change tracking.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Product types ordered by name.</returns>
    Task<IReadOnlyList<ProductType>> GetAllOrderedAsync(CancellationToken cancellationToken = default);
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