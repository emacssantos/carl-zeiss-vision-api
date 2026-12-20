namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies pagination and optional identifier filtering for the product-list endpoint.
/// </summary>
public sealed record GetProductsRequest : IProductQueryRequest
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <inheritdoc />
    public int PageIndex { get; init; }

    /// <inheritdoc />
    public int PageSize { get; init; } = 20;

    /// <inheritdoc />
    public int[]? Ids { get; init; }

    /// <inheritdoc />
    public bool IncludeProductType { get; init; }

    /// <inheritdoc />
    public bool IncludeProductInventory { get; init; }
}
