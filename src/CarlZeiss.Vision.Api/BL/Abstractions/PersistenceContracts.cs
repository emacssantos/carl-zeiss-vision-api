using CarlZeiss.Vision.Api.DM.Entities;

namespace CarlZeiss.Vision.Api.BL.Abstractions;

/// <summary>
/// Defines persistence operations required by product business workflows.
/// </summary>
public interface IProductRepository
{
    /// <summary>Adds a product to the current unit of work.</summary>
    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>Gets active products with their current inventory and product type.</summary>
    Task<IReadOnlyList<Product>> GetAllWithInventoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets an active product with inventory and type, optionally tracking changes.</summary>
    Task<Product?> GetByIdWithInventoryAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);

    /// <summary>Checks whether an active product already uses a name.</summary>
    Task<bool> NameExistsAsync(string name, int? excludingProductId, CancellationToken cancellationToken = default);

    /// <summary>Searches active products by a partial name.</summary>
    Task<IReadOnlyList<Product>> SearchByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Gets active products whose available stock falls in the inclusive range.</summary>
    Task<IReadOnlyList<Product>> GetByStockRangeAsync(int minimum, int maximum, CancellationToken cancellationToken = default);
}

/// <summary>
/// Defines persistence operations required by authentication workflows.
/// </summary>
public interface IUserRepository
{
    /// <summary>Gets a user by username.</summary>
    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);
}

/// <summary>
/// Defines persistence operations for product-type reference data.
/// </summary>
public interface IProductTypeRepository
{
    /// <summary>Gets all product types ordered by name.</summary>
    Task<IReadOnlyList<ProductType>> GetAllOrderedAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Commits changes made during one business operation.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Saves all pending changes in the current request scope.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
