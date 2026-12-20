using CarlZeiss.Vision.DM.Entities;
using CarlZeiss.Vision.DL.Repositories.Criteria;

namespace CarlZeiss.Vision.DL.Repositories.Interface;

/// <summary>
/// Defines product-type persistence operations.
/// </summary>
public interface IProductTypeRepository : IGenericRepository<ProductType>
{
    ProductType CreateProductType(string name, string? description);
    Task<IReadOnlyList<ProductType>> FindByCriteriaAsync(ProductTypeCriteria criteria, CancellationToken cancellationToken = default);
}
