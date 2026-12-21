using CarlZeiss.Vision.BL.Common.Abstractions;
using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Services;
using CarlZeiss.Vision.BL.Validations.Validators;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.DM.Entities;
using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Interface;
using CarlZeiss.Vision.DL.Repositories.Criteria;
using CarlZeiss.Vision.DL.UnitOfWork;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CarlZeiss.Vision.TL.UnitTests.Services;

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

    private readonly Mock<CarlZeiss.Vision.BL.Common.Services.Interface.IProductTypesService> _productTypesService = new();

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
        _productRepository
            .Setup(repository => repository.FindByCriteriaAsync(
                It.IsAny<ProductCriteria>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Product>());
        _productRepository
            .Setup(repository => repository.CreateProduct(
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<decimal>(),
                It.IsAny<int>(),
                It.IsAny<ProductInventory>()))
            .Returns((string name, string? description, decimal price, int productTypeId, ProductInventory inventory) =>
                new Product
                {
                    Name = name,
                    Description = description,
                    Price = price,
                    ProductTypeId = productTypeId,
                    ProductInventory = inventory,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
        _productRepository
            .Setup(repository => repository.CreateInitialInventory(It.IsAny<int>()))
            .Returns((int quantity) => CreateInventory(quantity));
        _productRepository
            .Setup(repository => repository.IncrementStock(It.IsAny<ProductInventory>(), It.IsAny<int>()))
            .Callback((ProductInventory inventory, int quantity) =>
            {
                if (quantity > int.MaxValue - inventory.QuantityAvailable)
                {
                    throw new ArgumentOutOfRangeException(nameof(quantity));
                }

                inventory.QuantityAvailable += quantity;
            });
        _productRepository
            .Setup(repository => repository.DecrementStock(It.IsAny<ProductInventory>(), It.IsAny<int>()))
            .Callback((ProductInventory inventory, int quantity) => inventory.QuantityAvailable -= quantity);
        _productRepository
            .Setup(repository => repository.UpdateDetails(
                It.IsAny<Product>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<decimal>(),
                It.IsAny<int>()))
            .Callback((Product product, string name, string? description, decimal price, int productTypeId) =>
            {
                product.Name = name;
                product.Description = description;
                product.Price = price;
                product.ProductTypeId = productTypeId;
                product.UpdatedAt = DateTime.UtcNow;
            });
        _productRepository
            .Setup(repository => repository.Deactivate(It.IsAny<Product>()))
            .Callback((Product product) =>
            {
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;
            });
        _productTypeRepository
            .Setup(repository => repository.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateProductType(1, "Eyewear"));
        _productTypesService
            .Setup(service => service.GetByIdsAsync(It.IsAny<int[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ProductTypeResponse>());
        _unitOfWork
            .Setup(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _service = new ProductService(
            _productRepository.Object,
            _productTypeRepository.Object,
            _productTypesService.Object,
            _unitOfWork.Object,
            new CreateProductCommandValidator(),
            new UpdateProductCommandValidator(),
            new ListRequestValidator(),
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
        result.Value.ProductTypeName.Should().Be("Eyewear");
        result.Value.StockQuantity.Should().Be(10);
        _productRepository.Verify(repository => repository.CreateInitialInventory(10), Times.Once);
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
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);
        var result = await _service.DecrementStockAsync(0, 3);
        result.IsSuccess.Should().BeTrue();
        result.Value!.StockQuantity.Should().Be(7);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifies insufficient stock is rejected without saving.
    /// </summary>
    [Fact]
    public async Task DecrementStockAsync_WithInsufficientStock_ReturnsStockInsufficient()
    {
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 2);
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
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);
        var result = await _service.IncrementStockAsync(0, 5);
        result.IsSuccess.Should().BeTrue();
        result.Value!.StockQuantity.Should().Be(15);
    }

    /// <summary>
    /// Verifies an increment that would overflow the stock value is rejected without saving.
    /// </summary>
    [Fact]
    public async Task IncrementStockAsync_WhenQuantityWouldOverflow_ReturnsInvalidStockQuantity()
    {
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 10);
        SetupTrackedProduct(product);

        var result = await _service.IncrementStockAsync(0, int.MaxValue);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.InvalidStockQuantity);
        product.ProductInventory.QuantityAvailable.Should().Be(10);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifies requested product types are loaded through the cached product-type service.
    /// </summary>
    [Fact]
    public async Task GetAllAsync_WithProductTypeInclude_UsesCachedTypesInsteadOfRepositoryInclude()
    {
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 10);
        _productRepository
            .Setup(repository => repository.FindByCriteriaAsync(
                It.Is<ProductCriteria>(criteria => !criteria.IncludeProductType),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([product]);
        _productTypesService
            .Setup(service => service.GetByIdsAsync(
                It.Is<int[]>(ids => ids.Length == 1 && ids[0] == 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ProductTypeResponse(1, "Eyewear", "Frames and glasses")]);

        var result = await _service.GetAllAsync(new GetProductsRequest { IncludeProductType = true });

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle()
            .Which.ProductType.Should().Be(new ProductTypeResponse(1, "Eyewear", "Frames and glasses"));
        _productRepository.Verify(
            repository => repository.FindByCriteriaAsync(
                It.Is<ProductCriteria>(criteria => !criteria.IncludeProductType),
                It.IsAny<CancellationToken>()),
            Times.Once);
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
        var result = await _service.GetByIdAsync(123456, new GetProductByIdRequest());
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ProductNotFound);
    }

    /// <summary>
    /// Verifies empty search text and invalid stock ranges are validation failures.
    /// </summary>
    [Fact]
    public async Task SearchAndStockRange_WithInvalidInput_ReturnValidationFailed()
    {
        var search = await _service.SearchByNameAsync(new SearchProductsRequest(" "));
        var range = await _service.GetByStockRangeAsync(new GetStockLevelProductsRequest(10, 1));
        search.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        range.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    /// <summary>
    /// Verifies update changes catalogue fields and saves.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WithValidCommand_UpdatesProduct()
    {
        var product = CreateProduct("Old Name", null, 50m, 1, 10);
        SetupTrackedProduct(product);
        _productRepository
            .Setup(repository => repository.NameExistsAsync("New Name", 123456, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var result = await _service.UpdateAsync(new UpdateProductCommand(123456, "New Name", "Updated", 75m, 1));
        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("New Name");
        result.Value.Price.Should().Be(75m);
        result.Value.ProductTypeName.Should().Be("Eyewear");
    }

    /// <summary>
    /// Verifies delete deactivates instead of removing the entity.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_DeactivatesProduct()
    {
        var product = CreateProduct("ZEISS Lens", null, 100m, 1, 10);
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
        var productType = new ProductType { Name = name };
        productType.GetType().GetProperty("Id")!.SetValue(productType, id);
        return productType;
    }

    private static Product CreateProduct(string name, string? description, decimal price, int productTypeId, int stock) =>
        new()
        {
            Name = name,
            Description = description,
            Price = price,
            ProductTypeId = productTypeId,
            ProductInventory = CreateInventory(stock),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    private static ProductInventory CreateInventory(int quantity) =>
        new()
        {
            QuantityAvailable = quantity,
            LastUpdatedAt = DateTime.UtcNow
        };
}