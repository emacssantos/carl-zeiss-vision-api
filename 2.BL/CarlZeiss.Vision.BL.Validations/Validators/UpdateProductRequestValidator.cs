using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates the update-product HTTP request.
/// </summary>
public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator(IValidator<UpdateProductCommand> productValidator)
    {
        RuleFor(request => request).CustomAsync(async (request, context, cancellationToken) =>
        {
            var command = new UpdateProductCommand(
                1,
                request.Name,
                request.Description,
                request.Price,
                request.ProductTypeId);
            var validation = await productValidator.ValidateAsync(command, cancellationToken);
            foreach (var error in validation.Errors.Where(error => error.PropertyName != nameof(UpdateProductCommand.Id)))
            {
                context.AddFailure(error);
            }
        });
        this.AddRequestIdRule();
    }
}
