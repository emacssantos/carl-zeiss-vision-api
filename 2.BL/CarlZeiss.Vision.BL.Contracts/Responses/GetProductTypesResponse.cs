using CarlZeiss.Vision.BL.Contracts.Entities;

namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a product type returned by the product-type-list endpoint.
/// </summary>
public sealed record GetProductTypesResponse(int Id, string Name, string? Description)
    : ProductTypeContract(Id, Name, Description)
{
    /// <summary>
    /// Creates the endpoint response from the business-layer product-type projection.
    /// </summary>
    public static GetProductTypesResponse From(ProductTypeResponse productType) =>
        new(productType.Id, productType.Name, productType.Description);
}
