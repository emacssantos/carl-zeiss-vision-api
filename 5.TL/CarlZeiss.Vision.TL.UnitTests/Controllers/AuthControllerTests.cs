using CarlZeiss.Vision.Api.Controllers;
using CarlZeiss.Vision.BL.Common.Errors;
using CarlZeiss.Vision.BL.Common.Models;
using CarlZeiss.Vision.BL.Common.Services.Interface;
using CarlZeiss.Vision.BL.Contracts.Requests;
using CarlZeiss.Vision.BL.Contracts.Responses;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CarlZeiss.Vision.TL.UnitTests.Controllers;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Login_ReturnsLoginResponseContract()
    {
        var service = new Mock<IAuthService>();
        service
            .Setup(authService => authService.LoginAsync(
                It.IsAny<LoginCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<CarlZeiss.Vision.BL.Common.Services.AuthLoginResult>.Success(
                new CarlZeiss.Vision.BL.Common.Services.AuthLoginResult(
                    "token", DateTime.UtcNow.AddMinutes(10), 1, "admin", "Admin")));
        var controller = new AuthController(service.Object);

        var result = await controller.Login(
            new LoginRequest("admin", "Password123!"),
            CancellationToken.None);

        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should()
            .BeOfType<LoginResponse>().Subject;
        response.AccessToken.Should().Be("token");
        response.ExpiresAtUtc.Should().BeAfter(DateTime.UtcNow);
        response.UserId.Should().Be(1);
        response.UserName.Should().Be("admin");
        response.Role.Should().Be("Admin");
    }
}
