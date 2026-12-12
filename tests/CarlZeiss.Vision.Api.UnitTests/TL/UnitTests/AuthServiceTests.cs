using CarlZeiss.Vision.Api.BL.Models;
using CarlZeiss.Vision.Api.BL.Services;
using CarlZeiss.Vision.Api.BL.Validators;
using CarlZeiss.Vision.Api.Common.Errors;
using CarlZeiss.Vision.Api.Common.Security;
using CarlZeiss.Vision.Api.DL.Repositories;
using CarlZeiss.Vision.Api.DM.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CarlZeiss.Vision.Api.UnitTests.TL.UnitTests;

/// <summary>
/// Unit tests for database-backed authentication.
/// </summary>
public sealed class AuthServiceTests
{
    /// <summary>
    /// The password hasher used to build the test user credential.
    /// </summary>
    private readonly PasswordHasher _hasher = new("test-pepper", 1000);

    /// <summary>
    /// Verifies valid credentials produce a login result through the mocked token service.
    /// </summary>
    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenResult()
    {
        var service = CreateService(out _, _hasher.HashPassword("Password123!", "c2FsdA=="), "c2FsdA==");
        var result = await service.LoginAsync(new LoginCommand("admin", "Password123!"));
        result.IsSuccess.Should().BeTrue();
        result.Value!.AccessToken.Should().Be("test-token");
        result.Value.UserName.Should().Be("admin");
    }

    /// <summary>
    /// Verifies a wrong password returns the generic invalid-credentials failure.
    /// </summary>
    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsInvalidCredentials()
    {
        var service = CreateService(out _, _hasher.HashPassword("Password123!", "c2FsdA=="), "c2FsdA==");
        var result = await service.LoginAsync(new LoginCommand("admin", "WrongPass123!"));
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.InvalidCredentials);
    }

    /// <summary>
    /// Verifies an unknown user returns the same generic failure as a wrong password.
    /// </summary>
    [Fact]
    public async Task LoginAsync_WithUnknownUser_ReturnsInvalidCredentials()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(repository => repository.GetByUserNameAsync("ghost", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var tokens = new Mock<IJwtTokenService>();
        var service = new AuthService(users.Object, _hasher, tokens.Object, new LoginCommandValidator(), NullLogger<AuthService>.Instance);
        var result = await service.LoginAsync(new LoginCommand("ghost", "Password123!"));
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.InvalidCredentials);
    }

    /// <summary>
    /// Creates an authentication service whose repository returns one active admin user.
    /// </summary>
    /// <param name="userRepository">The mocked repository created for assertions when needed.</param>
    /// <param name="passwordHash">The stored hash.</param>
    /// <param name="salt">The stored salt.</param>
    /// <returns>The authentication service.</returns>
    private AuthService CreateService(out Mock<IUserRepository> userRepository, string passwordHash, string salt)
    {
        var user = User.Create("admin", "Admin", passwordHash, salt);
        userRepository = new Mock<IUserRepository>();
        userRepository.Setup(repository => repository.GetByUserNameAsync("admin", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var tokens = new Mock<IJwtTokenService>();
        tokens.Setup(service => service.GenerateToken(user)).Returns(new AuthToken("test-token", DateTime.UtcNow.AddHours(1)));
        return new AuthService(userRepository.Object, _hasher, tokens.Object, new LoginCommandValidator(), NullLogger<AuthService>.Instance);
    }
}