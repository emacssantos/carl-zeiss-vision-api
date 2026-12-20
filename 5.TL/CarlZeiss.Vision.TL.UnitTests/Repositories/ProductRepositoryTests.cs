using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Impl;
using CarlZeiss.Vision.DL.Repositories.Criteria;
using CarlZeiss.Vision.DM.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.TL.UnitTests.Repositories;

public sealed class ProductRepositoryTests
{
    [Fact]
    public void CreateInitialInventory_WithValidQuantity_ReturnsInitializedInventory()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var inventory = repository.CreateInitialInventory(10);

        inventory.QuantityAvailable.Should().Be(10);
        inventory.LastUpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void CreateInitialInventory_WithNegativeQuantity_Throws()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var action = () => repository.CreateInitialInventory(-1);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void CreateProduct_TrimsTextAndInitializesActiveProduct()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = repository.CreateInitialInventory(10);

        var product = repository.CreateProduct("  ZEISS Lens  ", "  Description  ", 100m, 1, inventory);

        product.Name.Should().Be("ZEISS Lens");
        product.Description.Should().Be("Description");
        product.IsActive.Should().BeTrue();
        product.ProductInventory.QuantityAvailable.Should().Be(10);
        product.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void CreateProduct_WithBlankDescription_StoresNull()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);

        var product = repository.CreateProduct("Lens", "  ", 100m, 1, repository.CreateInitialInventory(0));

        product.Description.Should().BeNull();
    }

    [Fact]
    public void UpdateDetails_TrimsTextAndUpdatesTimestamp()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var product = new Product { Name = "Old", Price = 1m, ProductTypeId = 1 };

        repository.UpdateDetails(product, "  New  ", "  Description  ", 2m, 3);

        product.Name.Should().Be("New");
        product.Description.Should().Be("Description");
        product.Price.Should().Be(2m);
        product.ProductTypeId.Should().Be(3);
        product.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void UpdateDetails_WithBlankDescription_StoresNull()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var product = new Product { Name = "Lens", Description = "Previous" };

        repository.UpdateDetails(product, "Lens", "  ", 2m, 3);

        product.Description.Should().BeNull();
    }

    [Fact]
    public void Deactivate_MarksProductInactiveAndUpdatesTimestamp()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var product = new Product { IsActive = true };

        repository.Deactivate(product);

        product.IsActive.Should().BeFalse();
        product.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void IncrementStock_WithValidQuantity_UpdatesQuantityAndTimestamp()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 10, LastUpdatedAt = DateTime.MinValue };

        repository.IncrementStock(inventory, 5);

        inventory.QuantityAvailable.Should().Be(15);
        inventory.LastUpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IncrementStock_WithNonPositiveQuantity_Throws(int quantity)
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 10, LastUpdatedAt = DateTime.MinValue };

        var action = () => repository.IncrementStock(inventory, quantity);

        action.Should().Throw<ArgumentOutOfRangeException>();
        inventory.QuantityAvailable.Should().Be(10);
    }

    [Fact]
    public void IncrementStock_WhenResultWouldOverflow_ThrowsWithoutChangingInventory()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 10, LastUpdatedAt = DateTime.MinValue };

        var action = () => repository.IncrementStock(inventory, int.MaxValue);

        action.Should().Throw<ArgumentOutOfRangeException>();
        inventory.QuantityAvailable.Should().Be(10);
    }

    [Fact]
    public void DecrementStock_WithValidQuantity_UpdatesQuantityAndTimestamp()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 10, LastUpdatedAt = DateTime.MinValue };

        repository.DecrementStock(inventory, 3);

        inventory.QuantityAvailable.Should().Be(7);
        inventory.LastUpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DecrementStock_WithNonPositiveQuantity_Throws(int quantity)
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 10, LastUpdatedAt = DateTime.MinValue };

        var action = () => repository.DecrementStock(inventory, quantity);

        action.Should().Throw<ArgumentOutOfRangeException>();
        inventory.QuantityAvailable.Should().Be(10);
    }

    [Fact]
    public void DecrementStock_WhenQuantityExceedsAvailable_ThrowsWithoutChangingInventory()
    {
        using var context = CreateContext();
        var repository = new ProductRepository(context);
        var inventory = new ProductInventory { QuantityAvailable = 2, LastUpdatedAt = DateTime.MinValue };

        var action = () => repository.DecrementStock(inventory, 3);

        action.Should().Throw<InvalidOperationException>();
        inventory.QuantityAvailable.Should().Be(2);
    }

    [Fact]
    public async Task FindByCriteriaAsync_IncludesRequestedNavigationsAndReturnsActiveProducts()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        await AddProductAsync(context, productTypeId, "Zenith", 5);
        await AddProductAsync(context, productTypeId, "Alpha", 2);
        var inactiveProduct = await AddProductAsync(context, productTypeId, "Inactive", 1);
        inactiveProduct.IsActive = false;
        await context.SaveChangesAsync();
        var repository = new ProductRepository(context);

        var result = await repository.FindByCriteriaAsync(new ProductCriteria
        {
            IsActive = true,
            PageSize = 20,
            IncludeProductType = true,
            IncludeProductInventory = true
        });

        result.Select(product => product.Name).Should().Equal("Alpha", "Zenith");
        result[0].ProductType.Name.Should().Be("Eyewear");
        result[0].ProductInventory.QuantityAvailable.Should().Be(2);
    }

    [Fact]
    public async Task FindByCriteriaAsync_AppliesIdFilterBeforePagination()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        var bravo = await AddProductAsync(context, productTypeId, "Bravo", 1);
        var charlie = await AddProductAsync(context, productTypeId, "Charlie", 1);
        await AddProductAsync(context, productTypeId, "Alpha", 1);
        var repository = new ProductRepository(context);

        var result = await repository.FindByCriteriaAsync(new ProductCriteria
        {
            IsActive = true,
            PageIndex = 1,
            PageSize = 1,
            Ids = [bravo.Id, charlie.Id]
        });

        result.Select(product => product.Name).Should().Equal("Charlie");
    }

    [Fact]
    public async Task FindByCriteriaAsync_DoesNotLoadAssociatedEntitiesByDefault()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        await AddProductAsync(context, productTypeId, "No Includes", 4);
        var repository = new ProductRepository(context);

        var result = await repository.FindByCriteriaAsync(new ProductCriteria { IsActive = true });

        result.Should().ContainSingle();
        result[0].ProductType.Should().BeNull();
        result[0].ProductInventory.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdWithInventoryAsync_RespectsTrackingOption()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        var product = await AddProductAsync(context, productTypeId, "Tracked", 4);
        var repository = new ProductRepository(context);

        var noTrackingResult = await repository.GetByIdWithInventoryAsync(product.Id, trackChanges: false);
        var trackingResult = await repository.GetByIdWithInventoryAsync(product.Id, trackChanges: true);

        noTrackingResult.Should().NotBeNull();
        context.Entry(noTrackingResult!).State.Should().Be(EntityState.Detached);
        trackingResult.Should().NotBeNull();
        context.Entry(trackingResult!).State.Should().Be(EntityState.Unchanged);
    }

    [Fact]
    public async Task NameExistsAsync_OnlyMatchesActiveProductsAndHonorsExcludedId()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        var activeProduct = await AddProductAsync(context, productTypeId, "Active", 1);
        var inactiveProduct = await AddProductAsync(context, productTypeId, "Inactive", 1);
        inactiveProduct.IsActive = false;
        await context.SaveChangesAsync();
        var repository = new ProductRepository(context);

        (await repository.NameExistsAsync("Active", excludingProductId: null)).Should().BeTrue();
        (await repository.NameExistsAsync("Inactive", excludingProductId: null)).Should().BeFalse();
        (await repository.NameExistsAsync("Active", activeProduct.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task FindByCriteriaAsync_FiltersByPartialName()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        await AddProductAsync(context, productTypeId, "Vision Z", 1);
        await AddProductAsync(context, productTypeId, "Vision A", 1);
        var inactiveProduct = await AddProductAsync(context, productTypeId, "Vision Old", 1);
        inactiveProduct.IsActive = false;
        await AddProductAsync(context, productTypeId, "Other", 1);
        await context.SaveChangesAsync();
        var repository = new ProductRepository(context);

        var result = await repository.FindByCriteriaAsync(new ProductCriteria
        {
            IsActive = true,
            NameContains = "Vision",
            PageSize = 20
        });

        result.Select(product => product.Name).Should().Equal("Vision A", "Vision Z");
    }

    [Fact]
    public async Task FindByCriteriaAsync_FiltersByStockRange()
    {
        await using var context = CreateContext();
        var productTypeId = await AddProductTypeAsync(context);
        await AddProductAsync(context, productTypeId, "AtMinimum", 3);
        await AddProductAsync(context, productTypeId, "AtMaximum", 5);
        await AddProductAsync(context, productTypeId, "AboveMaximum", 6);
        var inactiveProduct = await AddProductAsync(context, productTypeId, "Inactive", 4);
        inactiveProduct.IsActive = false;
        await context.SaveChangesAsync();
        var repository = new ProductRepository(context);

        var result = await repository.FindByCriteriaAsync(new ProductCriteria
        {
            IsActive = true,
            MinimumStock = 3,
            MaximumStock = 5,
            PageSize = 20
        });

        result.Select(product => product.Name).Should().Equal("AtMaximum", "AtMinimum");
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<int> AddProductTypeAsync(AppDbContext context)
    {
        var productType = new ProductType { Name = "Eyewear" };
        context.ProductTypes.Add(productType);
        await context.SaveChangesAsync();
        return productType.Id;
    }

    private static async Task<Product> AddProductAsync(AppDbContext context, int productTypeId, string name, int stock)
    {
        var repository = new ProductRepository(context);
        var product = repository.CreateProduct(name, null, 25m, productTypeId, repository.CreateInitialInventory(stock));
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product;
    }
}
