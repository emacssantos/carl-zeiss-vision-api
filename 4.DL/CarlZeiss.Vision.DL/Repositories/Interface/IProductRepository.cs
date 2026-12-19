using CarlZeiss.Vision.DM.Entities;

namespace CarlZeiss.Vision.DL.Repositories.Interface;

/// <summary>
/// Defines product persistence operations and product-specific queries.
/// </summary>
public interface IProductRepository : IGenericRepository<Product>
{
    Product CreateProduct(string name, string? description, decimal price, int productTypeId, ProductInventory productInventory);
    void UpdateDetails(Product product, string name, string? description, decimal price, int productTypeId);
    void Deactivate(Product product);
    ProductInventory CreateInitialInventory(int initialQuantity);
    void IncrementStock(ProductInventory inventory, int quantity);
    void DecrementStock(ProductInventory inventory, int quantity);
    Task<IReadOnlyList<Product>> GetAllWithInventoryAsync(int pageIndex, int pageSize, int[]? ids, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithInventoryAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, int? excludingProductId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> SearchByNameAsync(string name, int pageIndex, int pageSize, int[]? ids, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetByStockRangeAsync(int minimum, int maximum, int pageIndex, int pageSize, int[]? ids, CancellationToken cancellationToken = default);
}
