using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.BL.Validators;
using FluentAssertions;

namespace CarlZeiss.Vision.Api.UnitTests.TL.UnitTests;

/// <summary>
/// Tests for FluentValidation rules in the business layer.
/// </summary>
public sealed class ValidatorTests
{
    /// <summary>
    /// Verifies a valid create-product command passes.
    /// </summary>
    [Fact]
    public async Task CreateProductValidator_WithValidCommand_Passes()
    {
        var validator = new CreateProductCommandValidator();
        var result = await validator.ValidateAsync(new CreateProductCommand("ZEISS Lens", "Description", 99.99m, 1, 10));
        result.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Verifies multiple invalid create-product fields are reported.
    /// </summary>
    /// <param name="name">The invalid name case.</param>
    /// <param name="price">The invalid price case.</param>
    /// <param name="initialStock">The invalid stock case.</param>
    [Theory]
    [MemberData(nameof(InvalidCreateProductCases))]
    public async Task CreateProductValidator_WithInvalidCommand_Fails(string name, decimal price, int initialStock)
    {
        var validator = new CreateProductCommandValidator();
        var result = await validator.ValidateAsync(new CreateProductCommand(name, null, price, 1, initialStock));
        result.IsValid.Should().BeFalse();
    }

    /// <summary>
    /// Verifies update commands require a positive identifier.
    /// </summary>
    [Fact]
    public async Task UpdateProductValidator_WithZeroId_Fails()
    {
        var validator = new UpdateProductCommandValidator();
        var result = await validator.ValidateAsync(new UpdateProductCommand(0, "ZEISS Lens", null, 10m, 1));
        result.IsValid.Should().BeFalse();
    }

    /// <summary>
    /// Verifies login validation for empty credentials and valid credentials.
    /// </summary>
    [Fact]
    public async Task LoginValidator_ValidatesRequiredFields()
    {
        var validator = new LoginCommandValidator();
        var invalid = await validator.ValidateAsync(new LoginCommand("", ""));
        var valid = await validator.ValidateAsync(new LoginCommand("admin", "Password123!"));
        invalid.IsValid.Should().BeFalse();
        valid.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// Gets invalid create-product cases, including decimal prices that cannot be used as attribute constants.
    /// </summary>
    public static IEnumerable<object[]> InvalidCreateProductCases
    {
        get
        {
            yield return new object[] { "", 10m, 1 };
            yield return new object[] { "ZEISS Lens", 0m, 1 };
            yield return new object[] { "ZEISS Lens", 10.999m, 1 };
            yield return new object[] { "ZEISS Lens", 10m, -1 };
        }
    }
}