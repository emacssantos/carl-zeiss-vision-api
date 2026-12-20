namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies search text, pagination, and optional identifier filtering for product search.
/// </summary>
/// <param name="Name">The partial product name.</param>
public sealed record SearchProductsRequest(string Name) : IProductQueryRequest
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
