using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.DM.Entities;

namespace CarlZeiss.Vision.Api.BL.Services;

/// <summary>
/// Defines product business operations.
/// </summary>
/// <remarks>
/// Methods return <see cref="Result{T}"/> for expected business failures so controllers can translate stable
/// <see cref="ErrorCodes"/> values into HTTP responses without catching exceptions for normal flow.
/// </remarks>
public interface IProductService
{
    /// <summary>
    /// Gets all active products with product type and current stock.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The products ordered by name.</returns>
    Task<Result<IReadOnlyList<Product>>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an active product by identifier.
    /// </summary>
    /// <param name="id">The six-digit product identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The product, or a not-found failure.</returns>
    Task<Result<Product>> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a product after validation and uniqueness checks.
    /// </summary>
    /// <param name="command">The creation command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created product, or a validation/conflict failure.</returns>
    Task<Result<Product>> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a product catalogue record.
    /// </summary>
    /// <param name="command">The update command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found/conflict failure.</returns>
    Task<Result<Product>> UpdateAsync(UpdateProductCommand command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deactivates a product instead of physically deleting it.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The deactivated product, or a not-found failure.</returns>
    Task<Result<Product>> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Decrements available stock by a positive quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to remove.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found/insufficient-stock failure.</returns>
    Task<Result<Product>> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Increments available stock by a positive quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found failure.</returns>
    Task<Result<Product>> IncrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches active products by a partial name match.
    /// </summary>
    /// <param name="name">The partial product name.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Matching products ordered by name.</returns>
    Task<Result<IReadOnlyList<Product>>> SearchByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets active products whose available stock is within an inclusive range.
    /// </summary>
    /// <param name="minimum">The inclusive minimum stock.</param>
    /// <param name="maximum">The inclusive maximum stock.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Products in the requested stock range.</returns>
    Task<Result<IReadOnlyList<Product>>> GetByStockRangeAsync(int minimum, int maximum, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets product types, using the cache because this is infrequently changing reference data.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Product types ordered by name.</returns>
    Task<Result<IReadOnlyList<ProductTypeResult>>> GetProductTypesAsync(CancellationToken cancellationToken = default);
}