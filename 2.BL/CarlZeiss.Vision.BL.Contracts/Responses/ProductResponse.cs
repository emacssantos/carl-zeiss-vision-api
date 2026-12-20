using CarlZeiss.Vision.BL.Contracts.Entities;

namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a product returned by the API, with associated data only when requested.
/// </summary>
public sealed record ProductResponse(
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
    /// Gets the associated product type when it was explicitly loaded.
    /// </summary>
    public ProductTypeResponse? ProductType { get; init; }
}
