namespace CarlZeiss.Vision.DM.Entities;

/// <summary>
/// Stores the current stock state for a product.
/// </summary>
/// <remarks>
/// Keeping inventory separate from the catalogue allows stock changes to update a small, concurrency-checked row
/// without rewriting product catalogue data.
/// </remarks>
public class ProductInventory
{
    /// <summary>
    /// Gets the product identifier. This is both the primary key and the foreign key to <see cref="Product"/>.
    /// </summary>
    public int ProductId { get; private set; }

    /// <summary>
    /// Gets the associated product, if the navigation has been loaded.
    /// </summary>
    public Product Product { get; private set; } = null!;

    /// <summary>
    /// Gets or sets the quantity currently available for sale.
    /// </summary>
    public int QuantityAvailable { get; set; }

    /// <summary>
    /// Gets the database row-version token used for optimistic concurrency checks.
    /// </summary>
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>
    /// Gets or sets the timestamp of the last stock change in UTC.
    /// </summary>
    public DateTime LastUpdatedAt { get; set; }
}
