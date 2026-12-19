using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates stock-addition query options.
/// </summary>
public sealed class AddToStockRequestValidator : AbstractValidator<AddToStockRequest>
{
    public AddToStockRequestValidator()
    {
        this.AddRequestIdRule();
    }
}
