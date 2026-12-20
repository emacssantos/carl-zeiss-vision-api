namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents one product in a product collection response.
/// </summary>
public sealed record ProductListItemResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int ProductTypeId,
    int? StockQuantity,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    /// <summary>
    /// Creates a collection item from the business-layer product projection.
    /// </summary>
    public static ProductListItemResponse From(ProductResponse product) =>
        new(product.Id, product.Name, product.Description, product.Price, product.ProductTypeId,
            product.StockQuantity, product.IsActive, product.CreatedAt, product.UpdatedAt);
}
