namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Represents the HTTP request body for updating a product.
/// </summary>
/// <param name="Name">The unique product name.</param>
/// <param name="Description">An optional product description.</param>
/// <param name="Price">The unit price.</param>
/// <param name="ProductTypeId">The product type identifier.</param>
public sealed record UpdateProductRequest(string Name, string? Description, decimal Price, int ProductTypeId) : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <summary>
    /// Gets whether the updated product should be returned as a one-item response list.
    /// </summary>
    public bool IncludeResults { get; init; }
}
