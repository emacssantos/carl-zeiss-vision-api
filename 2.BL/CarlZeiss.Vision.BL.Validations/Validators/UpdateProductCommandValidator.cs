using CarlZeiss.Vision.BL.Common.Models;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product-update commands.
/// </summary>
public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    /// <summary>
    /// Initializes the update-product validation rules.
    /// </summary>
    public UpdateProductCommandValidator()
    {
        RuleFor(command => command.Id).GreaterThan(0).WithMessage("Product identifier is required.");
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MinimumLength(2).WithMessage("Product name must contain at least 2 characters.")
            .MaximumLength(100).WithMessage("Product name must contain at most 100 characters.");
        RuleFor(command => command.Description)
            .MaximumLength(500).WithMessage("Product description must contain at most 500 characters.")
            .When(command => command.Description is not null);
        RuleFor(command => command.Price)
            .GreaterThan(0).WithMessage("Product price must be greater than zero.")
            .Must(price => decimal.Round(price, 2) == price).WithMessage("Product price must have at most two decimal places.");
        RuleFor(command => command.ProductTypeId)
            .GreaterThan(0).WithMessage("Product type is required.");
    }
}
