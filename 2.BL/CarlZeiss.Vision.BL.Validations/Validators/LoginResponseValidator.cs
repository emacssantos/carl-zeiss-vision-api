using CarlZeiss.Vision.BL.Contracts.Responses;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates the login response contract.
/// </summary>
public sealed class LoginResponseValidator : AbstractValidator<LoginResponse>
{
    public LoginResponseValidator()
    {
        RuleFor(response => response.AccessToken).NotEmpty();
        RuleFor(response => response.ExpiresAtUtc).GreaterThan(DateTime.UtcNow);
        RuleFor(response => response.UserId).GreaterThan(0);
        RuleFor(response => response.UserName).NotEmpty().MaximumLength(100);
        RuleFor(response => response.Role).NotEmpty().MaximumLength(100);
    }
}
