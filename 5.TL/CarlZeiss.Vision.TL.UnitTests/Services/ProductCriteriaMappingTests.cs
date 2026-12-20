using CarlZeiss.Vision.BL.Common.Mappings;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentAssertions;

namespace CarlZeiss.Vision.TL.UnitTests.Services;

public sealed class ProductCriteriaMappingTests
{
    [Fact]
    public void ToCriteria_ProductListMapsIncludesAndDefaultsActiveFilter()
    {
        var criteria = new GetProductsRequest
        {
            PageIndex = 2,
            PageSize = 10,
            Ids = [100001, 100002],
            IncludeProductType = true,
            IncludeProductInventory = true
        }.ToCriteria();

        criteria.IsActive.Should().BeTrue();
        criteria.PageIndex.Should().Be(2);
        criteria.PageSize.Should().Be(10);
        criteria.Ids.Should().Equal(100001, 100002);
        criteria.IncludeProductType.Should().BeTrue();
        criteria.IncludeProductInventory.Should().BeTrue();
    }

    [Fact]
    public void ToCriteria_StockLevelMapsRangeWithoutRequestingInventoryInclude()
    {
        var criteria = new GetStockLevelProductsRequest(3, 8).ToCriteria();

        criteria.MinimumStock.Should().Be(3);
        criteria.MaximumStock.Should().Be(8);
        criteria.IncludeProductInventory.Should().BeFalse();
    }
}
