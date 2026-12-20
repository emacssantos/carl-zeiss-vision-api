using CarlZeiss.Vision.DM.Entities;
using CarlZeiss.Vision.DL.Repositories.Criteria;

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
    Task<IReadOnlyList<Product>> FindByCriteriaAsync(ProductCriteria criteria, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithInventoryAsync(int id, bool trackChanges, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, int? excludingProductId, CancellationToken cancellationToken = default);
}
