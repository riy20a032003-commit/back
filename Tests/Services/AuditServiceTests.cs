using Moq;
using Xunit;
using FluentAssertions;
using Samadhan.API.Data;
using Samadhan.API.Services;
using Samadhan.API.Models;

namespace Samadhan.API.Tests.Services;

public class AuditServiceTests
{
    private readonly Mock<AppDbContext> _mockDbContext;
    private readonly AuditService _auditService;

    public AuditServiceTests()
    {
        _mockDbContext = new Mock<AppDbContext>();
        _auditService = new AuditService(_mockDbContext.Object);
    }

    [Fact]
    public async Task LogAsync_WithValidData_ShouldAddAuditLog()
    {
        // Arrange
        var userId = 1;
        var eventType = "Login";
        var refNo = "test@example.com";
        var status = "Success";

        _mockDbContext.Setup(x => x.AuditLogs.Add(It.IsAny<AuditLog>()));
        _mockDbContext.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogAsync(userId, eventType, refNo, status);

        // Assert
        _mockDbContext.Verify(x => x.AuditLogs.Add(It.IsAny<AuditLog>()), Times.Once);
        _mockDbContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LogAsync_ShouldStoreCorrectValues()
    {
        // Arrange
        var userId = 1;
        var eventType = "CreateCase";
        var refNo = "C00001";
        var status = "Success";
        var details = "Case created successfully";

        AuditLog? capturedLog = null;
        _mockDbContext.Setup(x => x.AuditLogs.Add(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(log => capturedLog = log);

        _mockDbContext.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _auditService.LogAsync(userId, eventType, refNo, status, details);

        // Assert
        capturedLog.Should().NotBeNull();
        capturedLog!.UserId.Should().Be(userId);
        capturedLog!.EventType.Should().Be(eventType);
        capturedLog!.RefNo.Should().Be(refNo);
        capturedLog!.Status.Should().Be(status);
        capturedLog!.Details.Should().Be(details);
    }
}