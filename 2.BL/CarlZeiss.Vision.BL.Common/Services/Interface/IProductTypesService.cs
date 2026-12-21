using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;

namespace CarlZeiss.Vision.BL.Common.Services.Interface;

/// <summary>
/// Defines product-type reference-data operations.
/// </summary>
public interface IProductTypesService
{
    /// <summary>
    /// Gets product types ordered by name.
    /// </summary>
    /// <param name="request">The pagination and identifier filter.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The requested page of product types ordered by name.</returns>
    Task<Result<IReadOnlyList<ProductTypeResponse>>> GetAllAsync(GetProductTypesRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets product types by ID using the reference-data cache.
    /// </summary>
    /// <param name="ids">The product-type identifiers to retrieve.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The matching product types.</returns>
    Task<IReadOnlyList<ProductTypeResponse>> GetByIdsAsync(int[] ids, CancellationToken cancellationToken = default);
}
