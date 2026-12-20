namespace CarlZeiss.Vision.BL.Contracts.Responses;

/// <summary>
/// Represents a product collection and lookups for its associated product types.
/// </summary>
public sealed record ProductListResponse(
    IReadOnlyList<ProductListItemResponse> Products,
    IReadOnlyDictionary<int, ProductTypeResponse> ProductTypesLookup)
{
    /// <summary>
    /// Creates a collection response with product types deduplicated by identifier.
    /// </summary>
    public static ProductListResponse From(IEnumerable<ProductResponse> products)
    {
        var productResponses = products.ToArray();
        var productTypes = productResponses
            .Select(product => product.ProductType)
            .OfType<ProductTypeResponse>()
            .DistinctBy(productType => productType.Id)
            .ToDictionary(productType => productType.Id);

        return new(
            productResponses.Select(ProductListItemResponse.From).ToArray(),
            productTypes);
    }
}
