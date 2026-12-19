using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates pagination and identifier filters shared by list requests.
/// </summary>
public sealed class ListRequestValidator : AbstractValidator<ListRequest>
{
    /// <summary>
    /// Initializes validation rules for bounded list queries.
    /// </summary>
    public ListRequestValidator()
    {
        this.AddListRequestRules();
        this.AddRequestIdRule();
    }
}
