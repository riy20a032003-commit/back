using Xunit;
using Moq;
using FluentAssertions;
using Samadhan.API.Data;
using Samadhan.API.Services;
using Samadhan.API.DTOs;
using Samadhan.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Samadhan.API.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<AppDbContext> _mockDbContext;
    private readonly Mock<JwtService> _mockJwtService;
    private readonly Mock<AuditService> _mockAuditService;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _mockDbContext = new Mock<AppDbContext>();
        _mockJwtService = new Mock<JwtService>(new Mock<IConfiguration>().Object);
        _mockAuditService = new Mock<AuditService>(_mockDbContext.Object);
        _authService = new AuthService(_mockDbContext.Object, _mockJwtService.Object, _mockAuditService.Object);
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_ShouldReturnSuccess()
    {
        // Arrange
        var request = new RegisterRequest(
            Name: "Test User",
            Email: "test@example.com",
            GstNo: "27ABCDE1234F1Z5",
            MobileNo: "9876543210"
        );
        _mockDbContext.Setup(x => x.Users.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(false);

        _mockDbContext.Setup(x => x.Users.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockDbContext.Setup(x => x.Users.Add(It.IsAny<User>()));
        _mockDbContext.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        _mockDbContext.Verify(x => x.Users.Add(It.IsAny<User>()), Times.Once);
        _mockDbContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ShouldReturnFailure()
    {
        // Arrange
        var request = new RegisterRequest(
            Name: "Test User",
            Email: "existing@example.com",
            GstNo: "27ABCDE1234F1Z5",
            MobileNo: "9876543210"
        );

        _mockDbContext.Setup(x => x.Users.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Email already registered");
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Password@123");
        var user = new User
        {
            Id = 1,
            Email = "test@example.com",
            Name = "Test User",
            Role = "ExternalUser",
            PasswordHash = hashedPassword,
            IsEmailVerified = true,
            IsActive = true
        };

        var request = new LoginRequest(
            Email: "test@example.com",
            Password: "Password@123"
        );

        _mockDbContext.Setup(x => x.Users.FirstOrDefaultAsync(
      It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(),
      It.IsAny<CancellationToken>()))
      .ReturnsAsync(user);

        _mockJwtService.Setup(x => x.Generate(user))
            .Returns(("test_token", DateTime.UtcNow.AddHours(12)));

        _mockAuditService.Setup(x => x.LogAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Token.Should().Be("test_token");
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ShouldReturnFailure()
    {
        // Arrange
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("CorrectPassword@123");
        var user = new User
        {
            Id = 1,
            Email = "test@example.com",
            PasswordHash = hashedPassword,
            IsActive = true
        };

        var request = new LoginRequest(
            Email: "test@example.com",
            Password: "WrongPassword@123"
        );

        _mockDbContext.Setup(x => x.Users.FirstOrDefaultAsync(
      It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>(),
      It.IsAny<CancellationToken>()))
      .ReturnsAsync(user);

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
    }
}