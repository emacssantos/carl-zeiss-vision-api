using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product-search query parameters.
/// </summary>
public sealed class SearchProductsRequestValidator : AbstractValidator<SearchProductsRequest>
{
    public SearchProductsRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Search name is required.");
        this.AddListRequestRules();
        this.AddRequestIdRule();
    }
}
