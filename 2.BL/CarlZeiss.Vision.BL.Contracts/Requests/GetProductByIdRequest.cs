namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies optional associated-data includes for a single-product lookup.
/// </summary>
public sealed record GetProductByIdRequest : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }

    /// <summary>Gets whether product-type data should be included.</summary>
    public bool IncludeProductType { get; init; }

    /// <summary>Gets whether inventory data should be included.</summary>
    public bool IncludeProductInventory { get; init; }
}
