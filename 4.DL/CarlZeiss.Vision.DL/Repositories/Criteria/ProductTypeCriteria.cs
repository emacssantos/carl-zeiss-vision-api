namespace CarlZeiss.Vision.DL.Repositories.Criteria;

/// <summary>
/// Defines filters and paging for product-type queries.
/// </summary>
public sealed class ProductTypeCriteria
{
    /// <summary>Gets or sets the exact product-type identifier filter.</summary>
    public int? Id { get; init; }

    /// <summary>Gets or sets an optional set of product-type identifiers.</summary>
    public int[]? Ids { get; init; }

    /// <summary>Gets or sets the exact product-type name filter.</summary>
    public string? Name { get; init; }

    /// <summary>Gets or sets a partial product-type name filter.</summary>
    public string? NameContains { get; init; }

    /// <summary>Gets or sets the exact product-type description filter.</summary>
    public string? Description { get; init; }

    /// <summary>Gets or sets the zero-based page index.</summary>
    public int PageIndex { get; init; }

    /// <summary>Gets or sets the maximum number of product types to return.</summary>
    public int PageSize { get; init; } = 20;
}
