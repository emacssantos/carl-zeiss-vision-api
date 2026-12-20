using CarlZeiss.Vision.BL.Contracts.Entities;

namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a product returned by the product-search endpoint.
/// </summary>
public sealed record SearchProductsResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int ProductTypeId,
    string? ProductTypeName,
    int? StockQuantity,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
    : ProductContract(Id, Name, Description, Price, ProductTypeId, ProductTypeName, StockQuantity, IsActive, CreatedAt, UpdatedAt)
{
    /// <summary>
    /// Creates the endpoint response from the business-layer product projection.
    /// </summary>
    public static SearchProductsResponse From(ProductResponse product) =>
        new(product.Id, product.Name, product.Description, product.Price, product.ProductTypeId, product.ProductTypeName,
            product.StockQuantity, product.IsActive, product.CreatedAt, product.UpdatedAt);
}
