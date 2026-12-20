using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates the create-product HTTP request.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator(IValidator<CreateProductCommand> productValidator)
    {
        RuleFor(request => request).CustomAsync(async (request, context, cancellationToken) =>
        {
            var command = new CreateProductCommand(
                request.Name,
                request.Description,
                request.Price,
                request.ProductTypeId,
                request.InitialStock);
            var validation = await productValidator.ValidateAsync(command, cancellationToken);
            foreach (var error in validation.Errors)
            {
                context.AddFailure(error);
            }
        });
        this.AddRequestIdRule();
    }
}
