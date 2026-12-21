using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Mappings;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.DL.Repositories.Criteria;
using CarlZeiss.Vision.DL.Repositories.Interface;
using FluentValidation;
using ZiggyCreatures.Caching.Fusion;

namespace CarlZeiss.Vision.BL.Common.Services;

/// <summary>
/// Implements product-type reference-data operations.
/// </summary>
#pragma warning disable CS0618
public sealed class ProductTypesService : Interface.IProductTypesService
#pragma warning restore CS0618
{
    private static readonly FusionCacheEntryOptions CacheEntryOptions = new()
    {
        Duration = TimeSpan.FromMinutes(10),
        MemoryCacheDuration = TimeSpan.FromMinutes(2),
        IsFailSafeEnabled = true,
        FailSafeMaxDuration = TimeSpan.FromHours(1),
        FailSafeThrottleDuration = TimeSpan.FromSeconds(30)
    };

    private readonly IProductTypeRepository _productTypeRepository;

    private readonly IValidator<ListRequest> _listRequestValidator;

    private readonly IFusionCache _cache;

    /// <summary>
    /// Initializes the product-types service.
    /// </summary>
    /// <param name="productTypeRepository">The product-type repository.</param>
    /// <param name="listRequestValidator">The shared list-request validator.</param>
    /// <param name="cache">The FusionCache instance.</param>
    public ProductTypesService(
        IProductTypeRepository productTypeRepository,
        IValidator<ListRequest> listRequestValidator,
        IFusionCache cache)
    {
        _productTypeRepository = productTypeRepository;
        _listRequestValidator = listRequestValidator;
        _cache = cache;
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

        var productTypes = await GetCachedProductTypesAsync(request.ToCriteria(), cancellationToken);
        return Result<IReadOnlyList<ProductTypeResponse>>.Success(productTypes);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductTypeResponse>> GetByIdsAsync(
        int[] ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var distinctIds = ids.Distinct().Order().ToArray();
        if (distinctIds.Length == 0)
        {
            return [];
        }

        return await GetCachedProductTypesAsync(
            new ProductTypeCriteria { Ids = distinctIds, PageSize = distinctIds.Length },
            cancellationToken);
    }

    private async Task<ProductTypeResponse[]> GetCachedProductTypesAsync(
        ProductTypeCriteria criteria,
        CancellationToken cancellationToken)
    {
        var ids = criteria.Ids is { Length: > 0 }
            ? string.Join(',', criteria.Ids.Distinct().Order())
            : "all";
        var cacheKey = $"product-types:v1:page:{criteria.PageIndex}:size:{criteria.PageSize}:ids:{ids}";

        return await _cache.GetOrSetAsync(
            cacheKey,
            async token =>
            {
                var productTypes = await _productTypeRepository.FindByCriteriaAsync(criteria, token);
                return productTypes.ToResponse().ToArray();
            },
            CacheEntryOptions,
            token: cancellationToken);
    }
}
