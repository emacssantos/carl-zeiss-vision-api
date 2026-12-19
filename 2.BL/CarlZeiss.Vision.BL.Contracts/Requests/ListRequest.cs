namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies common query parameters for list endpoints.
/// </summary>
public sealed record ListRequest : IListRequest
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <inheritdoc />
    public int PageIndex { get; init; }

    /// <inheritdoc />
    public int PageSize { get; init; } = 20;

    /// <inheritdoc />
    public int[]? Ids { get; init; }
}
