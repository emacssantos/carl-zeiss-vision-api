using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates stock-decrement query options.
/// </summary>
public sealed class DecrementStockRequestValidator : AbstractValidator<DecrementStockRequest>
{
    public DecrementStockRequestValidator()
    {
        this.AddRequestIdRule();
    }
}
