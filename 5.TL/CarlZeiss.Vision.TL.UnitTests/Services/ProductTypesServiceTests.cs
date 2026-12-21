using CarlZeiss.Vision.BL.Common.Services;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DL.Repositories.Criteria;
using CarlZeiss.Vision.DM.Entities;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.BL.Validations.Validators;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ZiggyCreatures.Caching.Fusion;

namespace CarlZeiss.Vision.TL.UnitTests.Services;

public sealed class ProductTypesServiceTests
{
    [Fact]
    public async Task GetAllAsync_MapsRepositoryResultsToContracts()
    {
        var repository = new Mock<IProductTypeRepository>();
        repository
            .Setup(productTypeRepository => productTypeRepository.FindByCriteriaAsync(
                It.IsAny<ProductTypeCriteria>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ProductType { Name = "Accessories" },
                new ProductType { Name = "Eyewear" }
            });
        var services = new ServiceCollection();
        services.AddFusionCache();
        using var provider = services.BuildServiceProvider();
        var service = new ProductTypesService(
            repository.Object,
            new ListRequestValidator(),
            provider.GetRequiredService<IFusionCache>());

        var request = new GetProductTypesRequest();
        var result = await service.GetAllAsync(request);
        var cachedResult = await service.GetAllAsync(request);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new[]
        {
            new ProductTypeResponse(0, "Accessories", null),
            new ProductTypeResponse(0, "Eyewear", null)
        });
        cachedResult.Value.Should().BeEquivalentTo(result.Value);
        repository.Verify(
            productTypeRepository => productTypeRepository.FindByCriteriaAsync(
                It.IsAny<ProductTypeCriteria>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdsAsync_CachesByDistinctSortedIds()
    {
        var repository = new Mock<IProductTypeRepository>();
        repository
            .Setup(productTypeRepository => productTypeRepository.FindByCriteriaAsync(
                It.Is<ProductTypeCriteria>(criteria =>
                    criteria.Ids!.Length == 2
                    && criteria.Ids[0] == 1
                    && criteria.Ids[1] == 2
                    && criteria.PageSize == 2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ProductType { Name = "Eyewear" } });
        var services = new ServiceCollection();
        services.AddFusionCache();
        using var provider = services.BuildServiceProvider();
        var service = new ProductTypesService(
            repository.Object,
            new ListRequestValidator(),
            provider.GetRequiredService<IFusionCache>());

        var first = await service.GetByIdsAsync([2, 1, 1]);
        var second = await service.GetByIdsAsync([1, 2]);

        first.Should().BeEquivalentTo(second);
        repository.Verify(
            productTypeRepository => productTypeRepository.FindByCriteriaAsync(
                It.IsAny<ProductTypeCriteria>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
