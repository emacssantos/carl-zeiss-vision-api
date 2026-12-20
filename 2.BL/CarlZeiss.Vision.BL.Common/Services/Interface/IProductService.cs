using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;

namespace CarlZeiss.Vision.BL.Common.Services.Interface;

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
    /// Gets all active products and only the requested associated data.
    /// </summary>
    /// <param name="request">Pagination, identifier filters, and optional associated-data includes.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The requested page of products ordered by name.</returns>
    Task<Result<IReadOnlyList<ProductResponse>>> GetAllAsync(GetProductsRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an active product by identifier.
    /// </summary>
    /// <param name="id">The six-digit product identifier.</param>
    /// <param name="request">Optional associated-data includes.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The product, or a not-found failure.</returns>
    Task<Result<ProductResponse>> GetByIdAsync(int id, GetProductByIdRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a product after validation and uniqueness checks.
    /// </summary>
    /// <param name="command">The creation command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created product, or a validation/conflict failure.</returns>
    Task<Result<ProductResponse>> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a product catalogue record.
    /// </summary>
    /// <param name="command">The update command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found/conflict failure.</returns>
    Task<Result<ProductResponse>> UpdateAsync(UpdateProductCommand command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deactivates a product instead of physically deleting it.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The deactivated product, or a not-found failure.</returns>
    Task<Result<ProductResponse>> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Decrements available stock by a positive quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to remove.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found/insufficient-stock failure.</returns>
    Task<Result<ProductResponse>> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Increments available stock by a positive quantity.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="quantity">The positive quantity to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated product, or a validation/not-found failure.</returns>
    Task<Result<ProductResponse>> IncrementStockAsync(int id, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches active products by a partial name match.
    /// </summary>
    /// <param name="name">The partial product name.</param>
    /// <param name="request">Search text, pagination, identifier filters, and optional associated-data includes.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The requested page of matching products ordered by name.</returns>
    Task<Result<IReadOnlyList<ProductResponse>>> SearchByNameAsync(SearchProductsRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets active products whose available stock is within an inclusive range.
    /// </summary>
    /// <param name="request">The stock range, pagination, and optional associated-data includes.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The requested page of products in the stock range.</returns>
    Task<Result<IReadOnlyList<ProductResponse>>> GetByStockRangeAsync(GetStockLevelProductsRequest request, CancellationToken cancellationToken = default);

}