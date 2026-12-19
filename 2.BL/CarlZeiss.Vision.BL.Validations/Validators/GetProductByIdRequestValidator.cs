using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product-by-ID route parameters.
/// </summary>
public sealed class GetProductByIdRequestValidator : AbstractValidator<GetProductByIdRequest>
{
    public GetProductByIdRequestValidator()
    {
        RuleFor(request => request.Id).GreaterThan(0).WithMessage("Product identifier must be greater than zero.");
        this.AddRequestIdRule();
    }
}
