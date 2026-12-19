using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Validations.Validators;
using FluentAssertions;

namespace CarlZeiss.Vision.TL.UnitTests.Validations;

public sealed class ListRequestValidatorTests
{
    private readonly ListRequestValidator _validator = new();

    [Fact]
    public void Validate_DefaultRequest_IsValid()
    {
        var result = _validator.Validate(new ListRequest());

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    [InlineData(int.MaxValue, 100)]
    public void Validate_InvalidPagination_IsRejected(int pageIndex, int pageSize)
    {
        var result = _validator.Validate(new ListRequest { PageIndex = pageIndex, PageSize = pageSize });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_NonPositiveFilteredId_IsRejected()
    {
        var result = _validator.Validate(new ListRequest { Ids = [0, 5] });

        result.IsValid.Should().BeFalse();
    }
}
