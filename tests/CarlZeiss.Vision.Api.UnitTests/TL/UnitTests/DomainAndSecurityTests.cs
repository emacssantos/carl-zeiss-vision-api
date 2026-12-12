using CarlZeiss.Vision.Api.Common.Security;
using CarlZeiss.Vision.Api.DM.Entities;
using FluentAssertions;

namespace CarlZeiss.Vision.Api.UnitTests.TL.UnitTests;

/// <summary>
/// Tests for PBKDF2 password hashing with per-user salts and the global pepper.
/// </summary>
public sealed class PasswordHasherTests
{
    /// <summary>
    /// Verifies that the same password produces different hashes when the per-user salt differs.
    /// </summary>
    [Fact]
    public void HashPassword_WithDifferentSalts_ProducesDifferentHashes()
    {
        var hasher = new PasswordHasher("test-pepper", 1000);
        var salt1 = hasher.GenerateSalt();
        var salt2 = hasher.GenerateSalt();
        var hash1 = hasher.HashPassword("Password123!", salt1);
        var hash2 = hasher.HashPassword("Password123!", salt2);
        hash1.Should().NotBe(hash2);
    }

    /// <summary>
    /// Verifies correct and incorrect password checks.
    /// </summary>
    [Fact]
    public void VerifyPassword_WithCorrectPassword_ReturnsTrueAndWithWrongPassword_ReturnsFalse()
    {
        var hasher = new PasswordHasher("test-pepper", 1000);
        var salt = hasher.GenerateSalt();
        var hash = hasher.HashPassword("Secret123!", salt);
        hasher.VerifyPassword("Secret123!", salt, hash).Should().BeTrue();
        hasher.VerifyPassword("Wrong123!", salt, hash).Should().BeFalse();
    }

    /// <summary>
    /// Verifies that the global pepper participates in the derived hash.
    /// </summary>
    [Fact]
    public void HashPassword_WithDifferentPepper_ProducesDifferentHash()
    {
        var salt = new PasswordHasher("pepper-a", 1000).GenerateSalt();
        var hashA = new PasswordHasher("pepper-a", 1000).HashPassword("Password123!", salt);
        var hashB = new PasswordHasher("pepper-b", 1000).HashPassword("Password123!", salt);
        hashA.Should().NotBe(hashB);
    }
}

/// <summary>
/// Tests for product, inventory, and user domain rules.
/// </summary>
public sealed class DomainEntityTests
{
    /// <summary>
    /// Verifies that product creation trims text and initializes inventory.
    /// </summary>
    [Fact]
    public void ProductCreate_InitializesActiveProductAndInventory()
    {
        var product = Product.Create("  ZEISS Lens  ", "  Description  ", 100m, 1, 10);
        product.Name.Should().Be("ZEISS Lens");
        product.Description.Should().Be("Description");
        product.IsActive.Should().BeTrue();
        product.ProductInventory.QuantityAvailable.Should().Be(10);
    }

    /// <summary>
    /// Verifies stock increment and decrement behavior.
    /// </summary>
    [Fact]
    public void ProductInventory_IncrementAndDecrement_UpdatesQuantity()
    {
        var inventory = ProductInventory.Create(10);
        inventory.IncrementStock(5);
        inventory.DecrementStock(3);
        inventory.QuantityAvailable.Should().Be(12);
    }

    /// <summary>
    /// Verifies that decrementing beyond available stock is rejected.
    /// </summary>
    [Fact]
    public void ProductInventory_DecrementBeyondAvailable_Throws()
    {
        var inventory = ProductInventory.Create(2);
        var action = () => inventory.DecrementStock(3);
        action.Should().Throw<InvalidOperationException>();
        inventory.QuantityAvailable.Should().Be(2);
    }

    /// <summary>
    /// Verifies that negative initial stock is rejected.
    /// </summary>
    [Fact]
    public void ProductInventory_CreateWithNegativeStock_Throws()
    {
        var action = () => ProductInventory.Create(-1);
        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    /// <summary>
    /// Verifies user factory defaults and deactivation.
    /// </summary>
    [Fact]
    public void UserCreate_WithBlankRole_UsesDefaultRoleAndCanDeactivate()
    {
        var user = User.Create("alice", " ", "hash", "salt");
        user.Role.Should().Be("User");
        user.IsActive.Should().BeTrue();
        user.Deactivate();
        user.IsActive.Should().BeFalse();
    }
}