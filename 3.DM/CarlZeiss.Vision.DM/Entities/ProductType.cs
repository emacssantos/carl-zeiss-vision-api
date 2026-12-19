namespace CarlZeiss.Vision.DM.Entities;

/// <summary>
/// Represents a reference-data category used to classify products.
/// </summary>
/// <remarks>
/// Product types are expected to be seeded and changed infrequently, so reads can be cached safely.
/// </remarks>
public class ProductType
{
    /// <summary>
    /// Gets the unique product-type identifier.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// Gets the display name of the product type.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets an optional description explaining which products belong to this type.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets the products assigned to this type.
    /// </summary>
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
