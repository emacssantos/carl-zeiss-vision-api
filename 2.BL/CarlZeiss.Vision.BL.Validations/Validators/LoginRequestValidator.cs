using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Contracts.Requests;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates the login HTTP request.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator(IValidator<LoginCommand> loginValidator)
    {
        RuleFor(request => request).CustomAsync(async (request, context, cancellationToken) =>
        {
            var validation = await loginValidator.ValidateAsync(
                new LoginCommand(request.UserName, request.Password),
                cancellationToken);
            foreach (var error in validation.Errors)
            {
                context.AddFailure(error);
            }
        });
        this.AddRequestIdRule();
    }
}
