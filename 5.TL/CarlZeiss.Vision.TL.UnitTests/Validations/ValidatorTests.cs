using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using CarlZeiss.Vision.BL.Validations.Validators;
using FluentAssertions;

namespace CarlZeiss.Vision.TL.UnitTests.Validations;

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
    /// Verifies the create-product request rejects an invalid product name.
    /// </summary>
    [Fact]
    public async Task CreateProductRequestValidator_WithEmptyName_RejectsRequest()
    {
        var result = await new CreateProductRequestValidator(new CreateProductCommandValidator())
            .ValidateAsync(new CreateProductRequest("", null, 10m, 1, 0));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateProductRequest.Name));
    }

    /// <summary>
    /// Verifies the update-product request rejects an invalid product type.
    /// </summary>
    [Fact]
    public async Task UpdateProductRequestValidator_WithNonPositiveProductType_RejectsRequest()
    {
        var result = await new UpdateProductRequestValidator(new UpdateProductCommandValidator())
            .ValidateAsync(new UpdateProductRequest("ZEISS Lens", null, 10m, 0));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(UpdateProductRequest.ProductTypeId));
    }

    /// <summary>
    /// Verifies login requests enforce the minimum password length.
    /// </summary>
    [Fact]
    public async Task LoginRequestValidator_WithShortPassword_RejectsRequest()
    {
        var result = await new LoginRequestValidator(new LoginCommandValidator())
            .ValidateAsync(new LoginRequest("admin", "short"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(LoginRequest.Password));
    }

    /// <summary>
    /// Verifies product-list requests enforce the maximum page size.
    /// </summary>
    [Fact]
    public void GetProductsRequestValidator_WithOversizedPage_RejectsRequest()
    {
        var result = new GetProductsRequestValidator().Validate(new GetProductsRequest { PageSize = 101 });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(GetProductsRequest.PageSize));
    }

    /// <summary>
    /// Verifies product detail requests require a positive identifier.
    /// </summary>
    [Fact]
    public void GetProductByIdRequestValidator_WithBlankRequestId_RejectsRequest()
    {
        var result = new GetProductByIdRequestValidator()
            .Validate(new GetProductByIdRequest { RequestId = " " });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(GetProductByIdRequest.RequestId));
    }

    /// <summary>
    /// Verifies delete options reject a blank request identifier when one is supplied.
    /// </summary>
    [Fact]
    public void DeleteProductRequestValidator_WithBlankRequestId_RejectsRequest()
    {
        var result = new DeleteProductRequestValidator().Validate(new DeleteProductRequest { RequestId = " " });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(DeleteProductRequest.RequestId));
    }

    /// <summary>
    /// Verifies stock-decrement options reject an empty request identifier when one is supplied.
    /// </summary>
    [Fact]
    public void DecrementStockRequestValidator_WithEmptyRequestId_RejectsRequest()
    {
        var result = new DecrementStockRequestValidator().Validate(new DecrementStockRequest { RequestId = "" });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(DecrementStockRequest.RequestId));
    }

    /// <summary>
    /// Verifies stock-addition options reject a blank request identifier when one is supplied.
    /// </summary>
    [Fact]
    public void AddToStockRequestValidator_WithBlankRequestId_RejectsRequest()
    {
        var result = new AddToStockRequestValidator().Validate(new AddToStockRequest { RequestId = " " });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(AddToStockRequest.RequestId));
    }

    /// <summary>
    /// Verifies product-search requests require search text.
    /// </summary>
    [Fact]
    public void SearchProductsRequestValidator_WithEmptyName_RejectsRequest()
    {
        var result = new SearchProductsRequestValidator().Validate(new SearchProductsRequest(""));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(SearchProductsRequest.Name));
    }

    /// <summary>
    /// Verifies stock-level requests reject a maximum below their minimum.
    /// </summary>
    [Fact]
    public void GetStockLevelProductsRequestValidator_WithMaximumBelowMinimum_RejectsRequest()
    {
        var result = new GetStockLevelProductsRequestValidator()
            .Validate(new GetStockLevelProductsRequest(10, 9));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(GetStockLevelProductsRequest.Max));
    }

    /// <summary>
    /// Verifies product-type list requests reject non-positive filtered identifiers.
    /// </summary>
    [Fact]
    public void GetProductTypesRequestValidator_WithNonPositiveIdFilter_RejectsRequest()
    {
        var result = new GetProductTypesRequestValidator()
            .Validate(new GetProductTypesRequest { Ids = [0] });

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error =>
            error.PropertyName.StartsWith(nameof(GetProductTypesRequest.Ids), StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies response entity and login contracts are validated before they are returned.
    /// </summary>
    [Fact]
    public void ResponseContractValidators_RejectInvalidOutput()
    {
        var product = new ProductResponse(0, "", null, 0m, 0, "", -1, true, default, null);
        var productType = new ProductTypeResponse(0, "", null);
        var login = new LoginResponse("", DateTime.MinValue, 0, "", "");

        new ProductContractValidator().Validate(product).IsValid.Should().BeFalse();
        new ProductTypeContractValidator().Validate(productType).IsValid.Should().BeFalse();
        new LoginResponseValidator().Validate(login).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ProductContractValidator_AllowsAssociatedFieldsToBeOmitted()
    {
        var product = new ProductResponse(
            100001,
            "ZEISS Lens",
            null,
            10m,
            1,
            null,
            null,
            true,
            DateTime.UtcNow,
            null);

        new ProductContractValidator().Validate(product).IsValid.Should().BeTrue();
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