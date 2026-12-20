using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.DM.Entities;

namespace CarlZeiss.Vision.BL.Common.Mappings;

/// <summary>
/// Maps domain entities to transport-safe response contracts.
/// </summary>
public static class ProductMappingExtensions
{
    /// <summary>
    /// Maps a product to its response contract.
    /// </summary>
    public static ProductResponse ToResponse(this Product product)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.ProductTypeId,
            product.ProductType?.Name,
            product.ProductInventory?.QuantityAvailable,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt)
        {
            ProductType = product.ProductType?.ToResponse()
        };
    }

    /// <summary>
    /// Maps products to their response contracts.
    /// </summary>
    public static IReadOnlyList<ProductResponse> ToResponse(this IEnumerable<Product> products)
    {
        return products.Select(product => product.ToResponse()).ToList();
    }

    /// <summary>
    /// Maps a product type to its response contract.
    /// </summary>
    public static ProductTypeResponse ToResponse(this ProductType productType)
    {
        return new ProductTypeResponse(productType.Id, productType.Name, productType.Description);
    }

    /// <summary>
    /// Maps product types to their response contracts.
    /// </summary>
    public static IReadOnlyList<ProductTypeResponse> ToResponse(this IEnumerable<ProductType> productTypes)
    {
        return productTypes.Select(productType => productType.ToResponse()).ToList();
    }
}
