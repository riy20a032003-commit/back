using Moq;
using Xunit;
using FluentAssertions;
using Samadhan.API.Data;
using Samadhan.API.Services;
using Samadhan.API.DTOs;
using Samadhan.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Samadhan.API.Tests.Services;

public class CaseServiceTests
{
    private readonly Mock<AppDbContext> _mockDbContext;
    private readonly Mock<AuditService> _mockAuditService;
    private readonly CaseService _caseService;

    public CaseServiceTests()
    {
        _mockDbContext = new Mock<AppDbContext>();
        _mockAuditService = new Mock<AuditService>(_mockDbContext.Object);
        _caseService = new CaseService(_mockDbContext.Object, (AuditService)_mockAuditService.Object);
    }

    public Mock<AppDbContext> MockDbContext => _mockDbContext;

    [Fact]
    public async Task ListAsync_WithValidRequest_ShouldReturnCases()
    {
        // Arrange
        var cases = new List<Case>
        {
            new Case
            {
                Id = 1,
                CaseNo = "C00001",
                BuyerName = "Buyer 1",
                SellerName = "Seller 1",
                Amount = 100000,
                Currency = "INR",
                Status = "Pending",
                FiledAt = DateTime.UtcNow
            }
        }.AsQueryable();

        var mockDbSet = new Mock<DbSet<Case>>();
        mockDbSet.As<IQueryable<Case>>().Setup(m => m.Provider).Returns(cases.Provider);
        mockDbSet.As<IQueryable<Case>>().Setup(m => m.Expression).Returns(cases.Expression);
        mockDbSet.As<IQueryable<Case>>().Setup(m => m.ElementType).Returns(cases.ElementType);
        mockDbSet.As<IQueryable<Case>>().Setup(m => m.GetEnumerator()).Returns(cases.GetEnumerator());

        MockDbContext.Setup(x => x.Cases).Returns(mockDbSet.Object);

        // Act
        var result = await _caseService.ListAsync(null, null, 1, 20);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task UpdateStatusAsync_WithValidRequest_ShouldUpdateStatus()
    {
        // Arrange
        var caseEntity = new Case
        {
            Id = 1,
            CaseNo = "C00001",
            Status = "Pending",
            CurrentStatus = "Pending"
        };

        var request = new UpdateStatusRequest(Status: "InProcess", Remarks: "Moving forward");

        MockDbContext.Setup(x => x.Cases.FindAsync(new object[] { 1 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(caseEntity);

        MockDbContext.Setup(x => x.CaseHistory.Add(It.IsAny<CaseHistory>()));
        MockDbContext.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _mockAuditService.Setup(x => x.LogAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _caseService.UpdateStatusAsync(1, request, 1);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        caseEntity.Status.Should().Be("InProcess");
    }
}