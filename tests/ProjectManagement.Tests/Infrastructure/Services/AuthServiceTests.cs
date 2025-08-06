using AutoFixture;
using AutoFixture.AutoNSubstitute;
using AutoFixture.Xunit2;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;
using ProjectManagement.Infrastructure.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;
namespace ProjectManagement.Tests.Infrastructure.Services
{
    public class AuthServiceTests
    {
        private readonly IFixture _fixture;
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            _fixture = new Fixture().Customize(new AutoNSubstituteCustomization { ConfigureMembers = true });
            _fixture.Behaviors.Add(new OmitOnRecursionBehavior());

            _userRepository = _fixture.Freeze<IUserRepository>();
            _configuration = _fixture.Freeze<IConfiguration>();

            // Setup configuration values using NSubstitute
            _configuration["Jwt:Issuer"].Returns("TestIssuer");
            _configuration["Jwt:Audience"].Returns("TestAudience");
            _configuration["Jwt:SecretKey"].Returns("ThisIsAValidSecretKeyForTestingPurposesWithSufficientLength");

            _sut = new AuthService(_userRepository, _configuration);
        }

        [Theory, AutoData]
        public void HashPassword_ShouldReturnNonEmptyString(string password)
        {
            // Arrange & Act
            var hashedPassword = _sut.HashPassword(password);

            // Assert
            hashedPassword.Should().NotBeNullOrEmpty();
            hashedPassword.Should().NotBe(password);
        }

        [Theory, AutoData]
        public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue(string password)
        {
            // Arrange
            var hashedPassword = _sut.HashPassword(password);

            // Act
            var result = _sut.VerifyPassword(password, hashedPassword);

            // Assert
            result.Should().BeTrue();
        }

        [Theory, AutoData]
        public void VerifyPassword_WithIncorrectPassword_ShouldReturnFalse(string correctPassword, string incorrectPassword)
        {
            // Arrange
            var hashedPassword = _sut.HashPassword(correctPassword);

            // Act
            var result = _sut.VerifyPassword(incorrectPassword, hashedPassword);

            // Assert
            result.Should().BeFalse();
        }

        [Theory, AutoData]
        public async Task AuthenticateAsync_WithValidCredentials_ShouldReturnToken(User user, string password)
        {
            // Arrange
            user.PasswordHash = _sut.HashPassword(password);
            _userRepository.GetByUsernameAsync(user.Username).Returns(user);

            // Act
            var token = await _sut.AuthenticateAsync(user.Username, password);

            // Assert
            token.Should().NotBeNullOrEmpty();
        }

        [Theory, AutoData]
        public async Task AuthenticateAsync_WithNonExistentUser_ShouldReturnNull(string username, string password)
        {
            // Arrange
            _userRepository.GetByUsernameAsync(username).Returns((User?)null);

            // Act
            var token = await _sut.AuthenticateAsync(username, password);

            // Assert
            token.Should().BeNull();
        }

        [Theory, AutoData]
        public async Task AuthenticateAsync_WithInvalidPassword_ShouldReturnNull(User user, string correctPassword, string incorrectPassword)
        {
            // Arrange
            user.PasswordHash = _sut.HashPassword(correctPassword);
            _userRepository.GetByUsernameAsync(user.Username).Returns(user);

            // Act
            var token = await _sut.AuthenticateAsync(user.Username, incorrectPassword);

            // Assert
            token.Should().BeNull();
        }

        [Theory, AutoData]
        public void GenerateToken_ShouldCreateValidJwtToken(string userId, string username)
        {
            // Arrange & Act
            var tokenString = _sut.GenerateToken(userId, username);

            // Assert
            tokenString.Should().NotBeNullOrEmpty();

            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(tokenString);

            token.Issuer.Should().Be("TestIssuer");
            token.Audiences.Should().Contain("TestAudience");

            token.Claims.Should().Contain(c => c.Type == ClaimTypes.NameIdentifier && c.Value == userId);
            token.Claims.Should().Contain(c => c.Type == ClaimTypes.Name && c.Value == username);
            token.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti);
        }
    }
}