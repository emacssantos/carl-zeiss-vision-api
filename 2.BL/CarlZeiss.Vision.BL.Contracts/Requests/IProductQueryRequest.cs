namespace CarlZeiss.Vision.BL.Contracts.Requests;

/// <summary>
/// Defines pagination and optional product-navigation includes for product queries.
/// </summary>
public interface IProductQueryRequest : IListRequest
{
    /// <summary>Gets whether product-type data should be included.</summary>
    bool IncludeProductType { get; }

    /// <summary>Gets whether inventory data should be included.</summary>
    bool IncludeProductInventory { get; }
}
