using CarlZeiss.Vision.BL.Common.Models;
using FluentValidation;

namespace CarlZeiss.Vision.BL.Validations.Validators;

/// <summary>
/// Validates login commands.
/// </summary>
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    /// <summary>
    /// Initializes the login validation rules.
    /// </summary>
    public LoginCommandValidator()
    {
        RuleFor(command => command.UserName)
            .NotEmpty().WithMessage("Username is required.")
            .MaximumLength(100).WithMessage("Username must contain at most 100 characters.");
        RuleFor(command => command.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must contain at least 8 characters.");
    }
}
