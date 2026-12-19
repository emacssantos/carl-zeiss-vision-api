using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product-type-list query parameters.
/// </summary>
public sealed class GetProductTypesRequestValidator : AbstractValidator<GetProductTypesRequest>
{
    public GetProductTypesRequestValidator()
    {
        this.AddListRequestRules();
        this.AddRequestIdRule();
    }
}
