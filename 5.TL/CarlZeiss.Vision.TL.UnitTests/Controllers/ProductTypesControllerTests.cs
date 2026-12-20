using CarlZeiss.Vision.Api.Controllers;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CarlZeiss.Vision.TL.UnitTests.Controllers;

public sealed class ProductTypesControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsProductTypeResponseContracts()
    {
        var productTypes = new[]
        {
            new GetProductTypesResponse(1, "Eyewear", null),
            new GetProductTypesResponse(2, "Sunglasses", null)
        };
        var service = new Mock<IProductTypesService>();
        service
            .Setup(productTypesService => productTypesService.GetAllAsync(It.IsAny<GetProductTypesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<ProductTypeResponse>>.Success(
                productTypes.Select(type => new ProductTypeResponse(type.Id, type.Name, type.Description)).ToArray()));
        var controller = new ProductTypesController(service.Object);

        var result = await controller.GetAll(new GetProductTypesRequest(), CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(productTypes);
        service.Verify(productTypesService => productTypesService.GetAllAsync(
            It.IsAny<GetProductTypesRequest>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
