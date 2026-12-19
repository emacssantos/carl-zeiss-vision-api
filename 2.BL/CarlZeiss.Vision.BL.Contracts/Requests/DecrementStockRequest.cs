namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies options for decrementing available stock.
/// </summary>
public sealed record DecrementStockRequest : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <summary>
    /// Gets whether the changed product should be returned as a one-item response list.
    /// </summary>
    public bool IncludeResults { get; init; }
}
