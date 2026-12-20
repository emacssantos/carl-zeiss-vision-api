namespace CarlZeiss.Vision.DL.Repositories.Criteria;

/// <summary>
/// Defines filters, paging, tracking, and requested navigations for product queries.
/// </summary>
public sealed class ProductCriteria
{
    /// <summary>Gets or sets the exact product identifier filter.</summary>
    public int? Id { get; init; }

    /// <summary>Gets or sets an optional set of product identifiers.</summary>
    public int[]? Ids { get; init; }

    /// <summary>Gets or sets the exact product name filter.</summary>
    public string? Name { get; init; }

    /// <summary>Gets or sets a partial product name filter.</summary>
    public string? NameContains { get; init; }

    /// <summary>Gets or sets the exact product description filter.</summary>
    public string? Description { get; init; }

    /// <summary>Gets or sets the exact product price filter.</summary>
    public decimal? Price { get; init; }

    /// <summary>Gets or sets the minimum product price filter.</summary>
    public decimal? MinimumPrice { get; init; }

    /// <summary>Gets or sets the maximum product price filter.</summary>
    public decimal? MaximumPrice { get; init; }

    /// <summary>Gets or sets the product-type identifier filter.</summary>
    public int? ProductTypeId { get; init; }

    /// <summary>Gets or sets whether products are active.</summary>
    public bool? IsActive { get; init; }

    /// <summary>Gets or sets the exact creation timestamp filter.</summary>
    public DateTime? CreatedAt { get; init; }

    /// <summary>Gets or sets the exact update timestamp filter.</summary>
    public DateTime? UpdatedAt { get; init; }

    /// <summary>Gets or sets the minimum available-stock filter.</summary>
    public int? MinimumStock { get; init; }

    /// <summary>Gets or sets the maximum available-stock filter.</summary>
    public int? MaximumStock { get; init; }

    /// <summary>Gets or sets the zero-based page index.</summary>
    public int PageIndex { get; init; }

    /// <summary>Gets or sets the maximum number of products to return.</summary>
    public int PageSize { get; init; } = 20;

    /// <summary>Gets or sets whether product-type navigation data is loaded.</summary>
    public bool IncludeProductType { get; init; }

    /// <summary>Gets or sets whether inventory navigation data is loaded.</summary>
    public bool IncludeProductInventory { get; init; }

    /// <summary>Gets or sets whether returned products are tracked by the context.</summary>
    public bool TrackChanges { get; init; }
}
