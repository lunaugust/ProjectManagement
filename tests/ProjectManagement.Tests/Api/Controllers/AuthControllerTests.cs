using AutoFixture;
using AutoFixture.AutoNSubstitute;
using AutoFixture.Xunit2;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using ProjectManagement.Api.Controllers;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Services;
using Xunit;

namespace ProjectManagement.Api.Tests.Controllers
{
    public class AuthControllerTests
    {
        private readonly IFixture _fixture;
        private readonly IAuthService _authService;
        private readonly AuthController _sut;

        public AuthControllerTests()
        {
            _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());
            _authService = _fixture.Freeze<IAuthService>();
            _sut = new AuthController(_authService);
        }

        [Theory, AutoData]
        public async Task Login_WithValidCredentials_ReturnsOkWithToken(LoginRequest request, string token)
        {
            // Arrange
            _authService.AuthenticateAsync(request.Username, request.Password).Returns(token);

            // Act
            var result = await _sut.Login(request);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<LoginResponse>().Which.Token.Should().Be(token);
        }

        [Theory, AutoData]
        public async Task Login_WithInvalidCredentials_ReturnsUnauthorized(LoginRequest request)
        {
            // Arrange
            _authService.AuthenticateAsync(request.Username, request.Password).Returns(Task.FromResult<string?>(null));

            // Act
            var result = await _sut.Login(request);

            // Assert
            result.Result.Should().BeOfType<UnauthorizedObjectResult>().Which.Value.Should().Be("Invalid credentials");
        }
    }
}
