using CarlZeiss.Vision.DL;
using CarlZeiss.Vision.DL.Repositories.Impl;
using CarlZeiss.Vision.DM.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CarlZeiss.Vision.TL.UnitTests.Repositories;

public sealed class UserRepositoryTests
{
    [Fact]
    public void CreateUser_TrimsUsernameAndDefaultsBlankRole()
    {
        using var context = CreateContext();
        var repository = new UserRepository(context);

        var user = repository.CreateUser("  alice  ", "  ", "hash", "salt");

        user.UserName.Should().Be("alice");
        user.Role.Should().Be("User");
        user.IsActive.Should().BeTrue();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void CreateUser_TrimsNonBlankRole()
    {
        using var context = CreateContext();
        var repository = new UserRepository(context);

        var user = repository.CreateUser("alice", "  Admin  ", "hash", "salt");

        user.Role.Should().Be("Admin");
    }

    [Fact]
    public void Deactivate_MarksUserInactiveAndUpdatesTimestamp()
    {
        using var context = CreateContext();
        var repository = new UserRepository(context);
        var user = new User { IsActive = true };

        repository.Deactivate(user);

        user.IsActive.Should().BeFalse();
        user.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task GetByUserNameAsync_ReturnsMatchingUser()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var repository = new UserRepository(context);
        context.Users.AddRange(
            repository.CreateUser("admin", "Admin", "hash", "salt"),
            repository.CreateUser("clinician", "User", "hash", "salt"));
        await context.SaveChangesAsync();

        var result = await repository.GetByUserNameAsync("clinician");

        result.Should().NotBeNull();
        result!.UserName.Should().Be("clinician");
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
