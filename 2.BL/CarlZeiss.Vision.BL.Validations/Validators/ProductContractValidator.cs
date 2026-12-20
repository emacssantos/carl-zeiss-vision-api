using CarlZeiss.Vision.BL.Contracts.Entities;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product response-contract invariants.
/// </summary>
public sealed class ProductContractValidator : AbstractValidator<ProductContract>
{
    public ProductContractValidator()
    {
        RuleFor(contract => contract.Id).InclusiveBetween(100000, 999999);
        RuleFor(contract => contract.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(contract => contract.Description).MaximumLength(500).When(contract => contract.Description is not null);
        RuleFor(contract => contract.Price)
            .GreaterThan(0)
            .Must(price => decimal.Round(price, 2) == price);
        RuleFor(contract => contract.ProductTypeId).GreaterThan(0);
        RuleFor(contract => contract.ProductTypeName)
            .NotEmpty()
            .MaximumLength(100)
            .When(contract => contract.ProductTypeName is not null);
        RuleFor(contract => contract.StockQuantity)
            .GreaterThanOrEqualTo(0)
            .When(contract => contract.StockQuantity.HasValue);
        RuleFor(contract => contract.CreatedAt).NotEqual(default(DateTime));
        RuleFor(contract => contract.UpdatedAt)
            .GreaterThanOrEqualTo(contract => contract.CreatedAt)
            .When(contract => contract.UpdatedAt.HasValue);
    }
}
