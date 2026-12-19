using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Impl;
using CarlZeiss.Vision.DM.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.TL.UnitTests.Repositories;

public sealed class GenericRepositoryTests
{
    [Fact]
    public async Task GenericOperations_AddQueryUpdateAndRemoveEntities()
    {
        await using var context = CreateContext();
        var repository = new TestRepository(context);
        var productType = await repository.AddAsync(new ProductType { Name = "Eyewear" });
        await context.SaveChangesAsync();

        (await repository.GetByIdAsync(productType.Id)).Should().NotBeNull();
        (await repository.GetAllAsync()).Should().ContainSingle();
        (await repository.FindAsync(type => type.Name == "Eyewear")).Should().NotBeNull();
        (await repository.ExistsAsync(type => type.Name == "Eyewear")).Should().BeTrue();

        repository.Update(productType);
        context.Entry(productType).State.Should().Be(EntityState.Modified);
        await context.SaveChangesAsync();

        repository.Remove(productType);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        (await repository.GetByIdAsync(productType.Id)).Should().BeNull();
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private sealed class TestRepository(AppDbContext context) : GenericRepository<ProductType>(context)
    {
    }
}
