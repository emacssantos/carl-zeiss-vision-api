using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates stock-level query parameters.
/// </summary>
public sealed class GetStockLevelProductsRequestValidator : AbstractValidator<GetStockLevelProductsRequest>
{
    public GetStockLevelProductsRequestValidator()
    {
        RuleFor(request => request.Min).GreaterThanOrEqualTo(0).WithMessage("Minimum stock must be zero or greater.");
        RuleFor(request => request.Max)
            .GreaterThanOrEqualTo(request => request.Min)
            .WithMessage("Maximum stock must be greater than or equal to minimum stock.");
        this.AddListRequestRules();
        this.AddRequestIdRule();
    }
}
