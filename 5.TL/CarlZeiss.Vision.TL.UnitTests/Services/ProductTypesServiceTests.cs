using CarlZeiss.Vision.BL.Common.Services;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DM.Entities;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.BL.Validations.Validators;
using FluentAssertions;
using Moq;

namespace CarlZeiss.Vision.TL.UnitTests.Services;

public sealed class ProductTypesServiceTests
{
    [Fact]
    public async Task GetAllAsync_MapsRepositoryResultsToContracts()
    {
        var repository = new Mock<IProductTypeRepository>();
        repository
            .Setup(productTypeRepository => productTypeRepository.GetAllOrderedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<int[]?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ProductType { Name = "Accessories" },
                new ProductType { Name = "Eyewear" }
            });
        var service = new ProductTypesService(repository.Object, new ListRequestValidator());

        var result = await service.GetAllAsync(new ListRequest());

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new[]
        {
            new ProductTypeResponse(0, "Accessories", null),
            new ProductTypeResponse(0, "Eyewear", null)
        });
    }
}
