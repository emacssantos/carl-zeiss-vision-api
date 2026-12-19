using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates the create-product HTTP request.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MinimumLength(2).WithMessage("Product name must contain at least 2 characters.")
            .MaximumLength(100).WithMessage("Product name must contain at most 100 characters.");
        RuleFor(request => request.Description)
            .MaximumLength(500).WithMessage("Product description must contain at most 500 characters.")
            .When(request => request.Description is not null);
        RuleFor(request => request.Price)
            .GreaterThan(0).WithMessage("Product price must be greater than zero.")
            .Must(price => decimal.Round(price, 2) == price).WithMessage("Product price must have at most two decimal places.");
        RuleFor(request => request.ProductTypeId).GreaterThan(0).WithMessage("Product type is required.");
        RuleFor(request => request.InitialStock)
            .GreaterThanOrEqualTo(0).WithMessage("Initial stock cannot be negative.")
            .LessThanOrEqualTo(1000000).WithMessage("Initial stock is too large.");
        this.AddRequestIdRule();
    }
}
