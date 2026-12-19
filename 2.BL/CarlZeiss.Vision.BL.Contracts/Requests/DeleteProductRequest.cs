namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies options for deactivating a product.
/// </summary>
public sealed record DeleteProductRequest : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <summary>
    /// Gets whether the deactivated product should be returned as a one-item response list.
    /// </summary>
    public bool IncludeResults { get; init; }
}
