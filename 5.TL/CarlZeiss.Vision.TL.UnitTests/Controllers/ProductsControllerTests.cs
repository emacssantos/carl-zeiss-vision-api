using CarlZeiss.Vision.Api.Controllers;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CarlZeiss.Vision.TL.UnitTests.Controllers;

public sealed class ProductsControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsProductsAndTypeLookup()
    {
        var product = CreateProductResponse(100001, "ZEISS One") with
        {
            ProductType = new ProductTypeResponse(1, "Eyewear", "Frames and glasses")
        };
        var products = new[] { product };
        var service = new Mock<IProductService>();
        service
            .Setup(productService => productService.GetAllAsync(It.IsAny<GetProductsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<ProductResponse>>.Success(products));
        var controller = new ProductsController(service.Object);

        var result = await controller.GetAll(new GetProductsRequest(), CancellationToken.None);

        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should()
            .BeOfType<ProductListResponse>().Subject;
        response.Products.Should().ContainSingle()
            .Which.Name.Should().Be("ZEISS One");
        response.Products[0].ProductTypeId.Should().Be(1);
        response.ProductTypesLookup.Should().ContainKey(1);
        response.ProductTypesLookup[1].Name.Should().Be("Eyewear");
    }

    [Fact]
    public async Task Create_WithIncludeResults_ReturnsCreatedResponseArray()
    {
        var product = CreateProductResponse(100002, "ZEISS Two");
        var service = new Mock<IProductService>();
        service
            .Setup(productService => productService.CreateAsync(
                It.IsAny<CreateProductCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProductResponse>.Success(product));
        var controller = new ProductsController(service.Object);

        var result = await controller.Create(
            new CreateProductRequest("ZEISS Two", null, 10m, 1, 2) { IncludeResults = true },
            CancellationToken.None);

        var created = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.Value.Should().BeAssignableTo<CreateProductResponse[]>().Which.Should().ContainSingle();
    }

    [Fact]
    public async Task Delete_WithoutIncludeResults_PreservesNoContentResponse()
    {
        var service = new Mock<IProductService>();
        service
            .Setup(productService => productService.DeleteAsync(100003, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProductResponse>.Success(CreateProductResponse(100003, "ZEISS Three")));
        var controller = new ProductsController(service.Object);

        var result = await controller.Delete(100003, new DeleteProductRequest(), CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_WithIncludeResults_ReturnsDeletedResponseArray()
    {
        var service = new Mock<IProductService>();
        service
            .Setup(productService => productService.DeleteAsync(100004, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProductResponse>.Success(CreateProductResponse(100004, "ZEISS Four")));
        var controller = new ProductsController(service.Object);

        var result = await controller.Delete(
            100004,
            new DeleteProductRequest { IncludeResults = true },
            CancellationToken.None);

        var values = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should()
            .BeAssignableTo<DeleteProductResponse[]>().Subject;
        values.Should().ContainSingle();
    }

    private static ProductResponse CreateProductResponse(int id, string name) =>
        new(id, name, null, 10m, 1, "Eyewear", 2, true, DateTime.UtcNow, null);
}
