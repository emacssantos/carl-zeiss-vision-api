using CarlZeiss.Vision.BL.Contracts.Entities;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates product-type response-contract invariants.
/// </summary>
public sealed class ProductTypeContractValidator : AbstractValidator<ProductTypeContract>
{
    public ProductTypeContractValidator()
    {
        RuleFor(contract => contract.Id).GreaterThan(0);
        RuleFor(contract => contract.Name).NotEmpty().MaximumLength(100);
        RuleFor(contract => contract.Description).MaximumLength(500).When(contract => contract.Description is not null);
    }
}
