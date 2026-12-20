namespace CarlZeiss.Vision.BL.Contracts.Entities;

/// <summary>
/// Represents the product data shared with API consumers.
/// </summary>
/// <param name="Id">The six-digit product identifier.</param>
/// <param name="Name">The product name.</param>
/// <param name="Description">The optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
/// <param name="ProductTypeName">The product type name, when the product type was included.</param>
/// <param name="StockQuantity">The available stock quantity, when inventory was included.</param>
/// <param name="IsActive">Whether the product is active.</param>
/// <param name="CreatedAt">The creation timestamp in UTC.</param>
/// <param name="UpdatedAt">The last update timestamp in UTC, if any.</param>
public abstract record ProductContract(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int ProductTypeId,
    string? ProductTypeName,
    int? StockQuantity,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt) : IContractEntity, IResponseContract;
