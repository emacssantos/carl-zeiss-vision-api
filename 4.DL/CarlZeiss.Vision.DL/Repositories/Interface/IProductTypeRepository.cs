using CarlZeiss.Vision.DM.Entities;

namespace CarlZeiss.Vision.DL.Repositories.Interface;

/// <summary>
/// Defines product-type persistence operations.
/// </summary>
public interface IProductTypeRepository : IGenericRepository<ProductType>
{
    ProductType CreateProductType(string name, string? description);
    Task<IReadOnlyList<ProductType>> GetAllOrderedAsync(int pageIndex, int pageSize, int[]? ids, CancellationToken cancellationToken = default);
}
