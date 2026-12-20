namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies stock bounds, pagination, and optional identifier filtering for stock-level searches.
/// </summary>
/// <param name="Min">The inclusive minimum stock.</param>
/// <param name="Max">The inclusive maximum stock.</param>
public sealed record GetStockLevelProductsRequest(int Min, int Max) : IProductQueryRequest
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
