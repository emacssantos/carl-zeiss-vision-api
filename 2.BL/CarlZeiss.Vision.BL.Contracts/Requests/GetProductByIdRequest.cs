namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Supplies the route identifier for a single-product lookup.
/// </summary>
/// <param name="Id">The product identifier.</param>
public sealed record GetProductByIdRequest(int Id) : IRequestBase
{
    /// <inheritdoc />
    public string? RequestId { get; init; }
}
