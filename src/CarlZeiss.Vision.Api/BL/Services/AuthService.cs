using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.Common.Security;
using CarlZeiss.Vision.Api.DL.Repositories;
using FluentValidation;

namespace CarlZeiss.Vision.Api.BL.Services;

/// <summary>
/// Represents a successful login containing the JWT and public user information.
/// </summary>
/// <param name="AccessToken">The encoded JWT access token.</param>
/// <param name="ExpiresAtUtc">The token expiry timestamp in UTC.</param>
/// <param name="UserId">The authenticated user identifier.</param>
/// <param name="UserName">The authenticated username.</param>
/// <param name="Role">The authenticated user role.</param>
public sealed record AuthLoginResult(string AccessToken, DateTime ExpiresAtUtc, int UserId, string UserName, string Role);

/// <summary>
/// Defines authentication operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Authenticates a user and creates an access token when the credentials are valid.
    /// </summary>
    /// <param name="command">The login command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A successful login result or an authentication/validation failure.</returns>
    Task<Result<AuthLoginResult>> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implements database-backed username/password authentication.
/// </summary>
/// <remarks>
/// The service loads the user row, verifies the supplied password against the stored PBKDF2 hash and per-user salt,
/// and only then creates a JWT. Unknown users, inactive users, and wrong passwords intentionally receive the same
/// generic invalid-credentials failure.
/// </remarks>
public sealed class AuthService : IAuthService
{
    /// <summary>
    /// The user repository.
    /// </summary>
    private readonly IUserRepository _userRepository;

    /// <summary>
    /// The password hasher.
    /// </summary>
    private readonly IPasswordHasher _passwordHasher;

    /// <summary>
    /// The JWT token service.
    /// </summary>
    private readonly IJwtTokenService _jwtTokenService;

    /// <summary>
    /// The login validator.
    /// </summary>
    private readonly IValidator<LoginCommand> _validator;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<AuthService> _logger;

    /// <summary>
    /// Initializes the authentication service.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="passwordHasher">The password hasher.</param>
    /// <param name="jwtTokenService">The JWT token service.</param>
    /// <param name="validator">The login validator.</param>
    /// <param name="logger">The logger.</param>
    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IValidator<LoginCommand> validator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _validator = validator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<AuthLoginResult>> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<AuthLoginResult>.Failure(
                ErrorCodes.ValidationFailed,
                string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var user = await _userRepository.GetByUserNameAsync(command.UserName.Trim(), cancellationToken);
        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(command.Password, user.Salt, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for username {UserName}.", command.UserName);
            return Result<AuthLoginResult>.Failure(ErrorCodes.InvalidCredentials, "Invalid username or password.");
        }

        var token = _jwtTokenService.GenerateToken(user);
        _logger.LogInformation("User {UserId} ({UserName}) authenticated successfully.", user.Id, user.UserName);
        return Result<AuthLoginResult>.Success(new AuthLoginResult(token.AccessToken, token.ExpiresAtUtc, user.Id, user.UserName, user.Role));
    }
}