using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Mappings;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.DL.Repositories.Interface;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Implements product-type reference-data operations.
/// </summary>
#pragma warning disable CS0618
public sealed class ProductTypesService : Interface.IProductTypesService
#pragma warning restore CS0618
{
    private readonly IProductTypeRepository _productTypeRepository;

    private readonly IValidator<ListRequest> _listRequestValidator;

    /// <summary>
    /// Initializes the product-types service.
    /// </summary>
    /// <param name="productTypeRepository">The product-type repository.</param>
    /// <param name="listRequestValidator">The shared list-request validator.</param>
    public ProductTypesService(
        IProductTypeRepository productTypeRepository,
        IValidator<ListRequest> listRequestValidator)
    {
        _productTypeRepository = productTypeRepository;
        _listRequestValidator = listRequestValidator;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductTypeResponse>>> GetAllAsync(
        GetProductTypesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await _listRequestValidator.ValidateAsync(request.ToListRequest(), cancellationToken);
        if (!validation.IsValid)
        {
            var message = string.Join("; ", validation.Errors.Select(error => error.ErrorMessage));
            return Result<IReadOnlyList<ProductTypeResponse>>.Failure(ErrorCodes.ValidationFailed, message);
        }

        var productTypes = await _productTypeRepository.FindByCriteriaAsync(request.ToCriteria(), cancellationToken);
        return Result<IReadOnlyList<ProductTypeResponse>>.Success(productTypes.ToResponse());
    }
}
