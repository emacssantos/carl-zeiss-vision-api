using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Criteria;
using CarlZeiss.Vision.DL.Repositories.Impl;
using CarlZeiss.Vision.DM.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.TL.UnitTests.Repositories;

public sealed class ProductTypeRepositoryTests
{
    [Fact]
    public void CreateProductType_TrimsTextAndNormalizesBlankDescription()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new AppDbContext(options);
        var repository = new ProductTypeRepository(context);

        var productType = repository.CreateProductType("  Eyewear  ", "  ");

        productType.Name.Should().Be("Eyewear");
        productType.Description.Should().BeNull();
    }

    [Fact]
    public void CreateProductType_TrimsNonBlankDescription()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var repository = new ProductTypeRepository(context);

        var productType = repository.CreateProductType("Eyewear", "  Prescription frames  ");

        productType.Description.Should().Be("Prescription frames");
    }

    [Fact]
    public async Task FindByCriteriaAsync_ReturnsTypesInNameOrder()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var repository = new ProductTypeRepository(context);
        context.ProductTypes.AddRange(
            repository.CreateProductType("Sunglasses", null),
            repository.CreateProductType("Eyewear", null));
        await context.SaveChangesAsync();

        var result = await repository.FindByCriteriaAsync(new ProductTypeCriteria { PageSize = 20 });

        result.Select(productType => productType.Name).Should().Equal("Eyewear", "Sunglasses");
    }

    [Fact]
    public async Task FindByCriteriaAsync_AppliesIdFilterBeforePagination()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var repository = new ProductTypeRepository(context);
        var sunglasses = repository.CreateProductType("Sunglasses", null);
        var eyewear = repository.CreateProductType("Eyewear", null);
        var accessories = repository.CreateProductType("Accessories", null);
        context.ProductTypes.AddRange(sunglasses, eyewear, accessories);
        await context.SaveChangesAsync();

        var result = await repository.FindByCriteriaAsync(new ProductTypeCriteria
        {
            PageIndex = 1,
            PageSize = 1,
            Ids = [eyewear.Id, sunglasses.Id]
        });

        result.Select(productType => productType.Name).Should().Equal("Sunglasses");
    }
}
