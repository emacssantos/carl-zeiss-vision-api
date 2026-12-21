using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.DL.Repositories.Criteria;

namespace CarlZeiss.Vision.BL.Common.Mappings;

/// <summary>
/// Converts validated API request objects into repository query criteria.
/// </summary>
public static class ProductCriteriaMappingExtensions
{
    /// <summary>Converts a product-list request into product criteria.</summary>
    public static ProductCriteria ToCriteria(this GetProductsRequest request) =>
        request.ToCriteria(includeProductTypeNavigation: true);

    internal static ProductCriteria ToCriteria(
        this GetProductsRequest request,
        bool includeProductTypeNavigation) =>
        new()
        {
            IsActive = true,
            Ids = request.Ids,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            IncludeProductType = includeProductTypeNavigation && request.IncludeProductType,
            IncludeProductInventory = request.IncludeProductInventory
        };

    /// <summary>Converts a product-detail request into product criteria.</summary>
    public static ProductCriteria ToCriteria(this GetProductByIdRequest request, int id) =>
        request.ToCriteria(id, includeProductTypeNavigation: true);

    internal static ProductCriteria ToCriteria(
        this GetProductByIdRequest request,
        int id,
        bool includeProductTypeNavigation) =>
        new()
        {
            Id = id,
            IsActive = true,
            PageSize = 1,
            IncludeProductType = includeProductTypeNavigation && request.IncludeProductType,
            IncludeProductInventory = request.IncludeProductInventory
        };

    /// <summary>Converts a product-search request into product criteria.</summary>
    public static ProductCriteria ToCriteria(this SearchProductsRequest request) =>
        request.ToCriteria(includeProductTypeNavigation: true);

    internal static ProductCriteria ToCriteria(
        this SearchProductsRequest request,
        bool includeProductTypeNavigation) =>
        new()
        {
            IsActive = true,
            NameContains = request.Name.Trim(),
            Ids = request.Ids,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            IncludeProductType = includeProductTypeNavigation && request.IncludeProductType,
            IncludeProductInventory = request.IncludeProductInventory
        };

    /// <summary>Converts a stock-level request into product criteria.</summary>
    public static ProductCriteria ToCriteria(this GetStockLevelProductsRequest request) =>
        request.ToCriteria(includeProductTypeNavigation: true);

    internal static ProductCriteria ToCriteria(
        this GetStockLevelProductsRequest request,
        bool includeProductTypeNavigation) =>
        new()
        {
            IsActive = true,
            MinimumStock = request.Min,
            MaximumStock = request.Max,
            Ids = request.Ids,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            IncludeProductType = includeProductTypeNavigation && request.IncludeProductType,
            IncludeProductInventory = request.IncludeProductInventory
        };

    /// <summary>Converts a product-type-list request into product-type criteria.</summary>
    public static ProductTypeCriteria ToCriteria(this GetProductTypesRequest request) =>
        new()
        {
            Ids = request.Ids,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };

    /// <summary>Converts common pagination fields to the service's validation model.</summary>
    public static ListRequest ToListRequest(this IListRequest request) =>
        new()
        {
            RequestId = request.RequestId,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            Ids = request.Ids
        };
}
