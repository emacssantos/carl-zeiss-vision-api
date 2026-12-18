using CarlZeiss.Vision.Api.BL.Abstractions;
using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.BL.Services;
using CarlZeiss.Vision.Api.BL.Validators;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.DM.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CarlZeiss.Vision.Api.UnitTests.TL.UnitTests;

/// <summary>
/// Unit tests for <see cref="ProductService"/> using mocked persistence contracts.
/// </summary>
public sealed class ProductServiceTests
{
    /// <summary>
    /// The mocked product repository.
    /// </summary>
    private readonly Mock<IProductRepository> _productRepository = new();

    /// <summary>
    /// The mocked product-type repository.
    /// </summary>
    private readonly Mock<IProductTypeRepository> _productTypeRepository = new();

    /// <summary>
    /// The mocked unit of work.
    /// </summary>
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    /// <summary>
    /// The service under test.
    /// </summary>
    private readonly ProductService _service;

    /// <summary>
    /// Initializes mocks with a default product type (Id 1) available from the repository.
    /// </summary>
    public ProductServiceTests()
    {
        _productTypeRepository
            .Setup(repository => repository.GetAllOrderedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { CreateProductType(1, "Eyewear") });
        _unitOfWork
            .Setup(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _service = new ProductService(
            _productRepository.Object,
            _productTypeRepository.Object,
            _unitOfWork.Object,
            new CreateProductCommandValidator(),
            new UpdateProductCommandValidator(),
            NullLogger<ProductService>.Instance);
    }

    /// <summary>
    /// Verifies a valid creation is added and saved.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithValidCommand_SavesAndReturnsProduct()
    {
        _productRepository
            .Setup(repository => repository.NameExistsAsync("ZEISS Lens", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _productRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product product, CancellationToken _) => product);
        var result = await _service.CreateAsync(new CreateProductCommand("ZEISS Lens", null, 100m, 1, 10));
        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("ZEISS Lens");
        result.Value.ProductInventory.QuantityAvailable.Should().Be(10);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies duplicate names are rejected before persistence.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithDuplicateName_ReturnsProductAlreadyExists()
    {
        _productRepository
            .Setup(repository => repository.NameExistsAsync("ZEISS Lens", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var result = await _service.CreateAsync(new CreateProductCommand("ZEISS Lens", null, 100m, 1, 10));
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ProductAlreadyExists);
        _productRepository.Verify(repository => repository.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies an unknown product type is rejected.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithUnknownProductType_ReturnsProductTypeNotFound()
    {
        var result = await _service.CreateAsync(new CreateProductCommand("ZEISS Lens", null, 100m, 999, 10));
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ProductTypeNotFound);
    }

    /// <summary>
    /// Verifies a validation failure is returned for an invalid command.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WithInvalidCommand_ReturnsValidationFailed()
    {
        var result = await _service.CreateAsync(new CreateProductCommand("", null, 0m, 1, -1));
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    /// <summary>
    /// Verifies stock decrement updates quantity and saves.
    /// </summary>
    [Fact]
    public async Task DecrementStockAsync_WithSufficientStock_ReducesQuantity()
    {
        var product = Product.Create("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);
        var result = await _service.DecrementStockAsync(0, 3);
        result.IsSuccess.Should().BeTrue();
        result.Value!.ProductInventory.QuantityAvailable.Should().Be(7);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies insufficient stock is rejected without saving.
    /// </summary>
    [Fact]
    public async Task DecrementStockAsync_WithInsufficientStock_ReturnsStockInsufficient()
    {
        var product = Product.Create("ZEISS Lens", null, 100m, 1, 2);
        SetupTrackedProduct(product);
        var result = await _service.DecrementStockAsync(0, 5);
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.StockInsufficient);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies non-positive stock quantities are rejected.
    /// </summary>
    [Fact]
    public async Task DecrementStockAsync_WithZeroQuantity_ReturnsInvalidStockQuantity()
    {
        var result = await _service.DecrementStockAsync(1, 0);
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.InvalidStockQuantity);
    }

    /// <summary>
    /// Verifies stock increment updates quantity.
    /// </summary>
    [Fact]
    public async Task IncrementStockAsync_AddsQuantity()
    {
        var product = Product.Create("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);
        var result = await _service.IncrementStockAsync(0, 5);
        result.IsSuccess.Should().BeTrue();
        result.Value!.ProductInventory.QuantityAvailable.Should().Be(15);
    }

    /// <summary>
    /// Verifies an increment that would overflow the stock value is rejected without saving.
    /// </summary>
    [Fact]
    public async Task IncrementStockAsync_WhenQuantityWouldOverflow_ReturnsInvalidStockQuantity()
    {
        var product = Product.Create("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);

        var result = await _service.IncrementStockAsync(0, int.MaxValue);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.InvalidStockQuantity);
        product.ProductInventory.QuantityAvailable.Should().Be(10);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies a database name conflict is returned as a client-visible conflict.
    /// </summary>
    [Fact]
    public async Task CreateAsync_WhenNameConflictOccursDuringSave_ReturnsProductAlreadyExists()
    {
        _productRepository
            .Setup(repository => repository.NameExistsAsync("ZEISS Lens", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _productRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product product, CancellationToken _) => product);
        _unitOfWork
            .Setup(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DuplicateProductNameException(new InvalidOperationException()));

        var result = await _service.CreateAsync(new CreateProductCommand("ZEISS Lens", null, 100m, 1, 10));

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ProductAlreadyExists);
    }

    /// <summary>
    /// Verifies missing products return the not-found code.
    /// </summary>
    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsProductNotFound()
    {
        _productRepository
            .Setup(repository => repository.GetByIdWithInventoryAsync(123456, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);
        var result = await _service.GetByIdAsync(123456);
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ProductNotFound);
    }

    /// <summary>
    /// Verifies empty search text and invalid stock ranges are validation failures.
    /// </summary>
    [Fact]
    public async Task SearchAndStockRange_WithInvalidInput_ReturnValidationFailed()
    {
        var search = await _service.SearchByNameAsync(" ");
        var range = await _service.GetByStockRangeAsync(10, 1);
        search.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        range.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    /// <summary>
    /// Verifies update changes catalogue fields and saves.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidCommand_UpdatesProduct()
    {
        var product = Product.Create("Old Name", null, 50m, 1, 10);
        SetupTrackedProduct(product);
        _productRepository
            .Setup(repository => repository.NameExistsAsync("New Name", 123456, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var result = await _service.UpdateAsync(new UpdateProductCommand(123456, "New Name", "Updated", 75m, 1));
        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("New Name");
        result.Value.Price.Should().Be(75m);
    }

    /// <summary>
    /// Verifies delete deactivates instead of removing the entity.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_DeactivatesProduct()
    {
        var product = Product.Create("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);
        var result = await _service.DeleteAsync(0);
        result.IsSuccess.Should().BeTrue();
        result.Value!.IsActive.Should().BeFalse();
    }

    /// <summary>
    /// Sets up the tracked-product repository query used by mutating operations.
    /// </summary>
    /// <param name="product">The product returned by the mock.</param>
    private void SetupTrackedProduct(Product product)
    {
        _productRepository
            .Setup(repository => repository.GetByIdWithInventoryAsync(It.IsAny<int>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
    }

    /// <summary>
    /// Creates a product type and assigns its identity through reflection for test setup.
    /// </summary>
    /// <param name="id">The identifier to assign.</param>
    /// <param name="name">The type name.</param>
    /// <returns>The product type.</returns>
    /// <remarks>
    /// Production code never sets identities directly; the database does. Tests need a stable id without EF Core.
    /// </remarks>
    private static ProductType CreateProductType(int id, string name)
    {
        var productType = ProductType.Create(name, null);
        productType.GetType().GetProperty("Id")!.SetValue(productType, id);
        return productType;
    }
}