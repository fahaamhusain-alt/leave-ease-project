using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.Domain.Exceptions;
using LeaveEase.Api.DTOs;
using LeaveEase.Api.Repositories;
using LeaveEase.Api.Services;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace LeaveEase.Tests;

public sealed class LeaveServiceTests
{
    private readonly Mock<ILeaveRepository> _repoMock = new();
    private readonly Mock<IDbContextTransaction> _txMock = new();
    private readonly LeaveService _sut;

    public LeaveServiceTests()
    {
        _repoMock.Setup(r => r.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_txMock.Object);
        _sut = new LeaveService(_repoMock.Object, NullLogger<LeaveService>.Instance);
    }

    [Fact]
    public async Task ReviewLeaveRequestAsync_ApprovePending_DeductsBalanceAndCommitsTransaction()
    {
        var employee = new User { Id = 1, FullName = "Aarav Sharma", Email = "emp@test.com", Department = "Engineering", Role = UserRole.Employee };
        var manager = new User { Id = 2, FullName = "Vikram Mehta", Email = "mgr@test.com", Department = "Engineering", Role = UserRole.Manager };
        var balance = new LeaveBalance { Id = 10, UserId = 1, LeaveType = LeaveType.Annual, TotalAllocatedDays = 18, UsedDays = 3 };
        var request = new LeaveRequest
        {
            Id = 100,
            UserId = 1,
            User = employee,
            LeaveType = LeaveType.Annual,
            StartDate = new DateOnly(2026, 12, 10),
            EndDate = new DateOnly(2026, 12, 12),
            TotalDays = 3,
            Reason = "Family trip",
            Status = LeaveStatus.Pending
        };

        _repoMock.Setup(r => r.GetRequestByIdWithUsersAsync(100, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _repoMock.Setup(r => r.GetBalanceAsync(1, LeaveType.Annual, It.IsAny<CancellationToken>())).ReturnsAsync(balance);
        _repoMock.Setup(r => r.GetUserByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(manager);

        var result = await _sut.ReviewLeaveRequestAsync(100, managerId: 2, approve: true, "Enjoy!");

        Assert.Equal("Approved", result.Status);
        Assert.Equal(6, balance.UsedDays);
        Assert.Equal(12, balance.RemainingDays);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReviewLeaveRequestAsync_RejectPending_DoesNotDeductBalance()
    {
        var employee = new User { Id = 1, FullName = "Aarav Sharma", Email = "emp@test.com", Department = "Engineering" };
        var manager = new User { Id = 2, FullName = "Vikram Mehta", Email = "mgr@test.com", Department = "Engineering", Role = UserRole.Manager };
        var request = new LeaveRequest
        {
            Id = 101,
            UserId = 1,
            User = employee,
            LeaveType = LeaveType.Casual,
            StartDate = new DateOnly(2026, 12, 15),
            EndDate = new DateOnly(2026, 12, 15),
            TotalDays = 1,
            Reason = "Personal errand",
            Status = LeaveStatus.Pending
        };

        _repoMock.Setup(r => r.GetRequestByIdWithUsersAsync(101, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _repoMock.Setup(r => r.GetUserByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(manager);

        var result = await _sut.ReviewLeaveRequestAsync(101, managerId: 2, approve: false, "Sprint release day.");

        Assert.Equal("Rejected", result.Status);
        _repoMock.Verify(r => r.GetBalanceAsync(It.IsAny<int>(), It.IsAny<LeaveType>(), It.IsAny<CancellationToken>()), Times.Never);
        _txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReviewLeaveRequestAsync_SelfApproval_ThrowsForbiddenException()
    {
        var manager = new User { Id = 2, FullName = "Vikram Mehta", Email = "mgr@test.com", Department = "Engineering", Role = UserRole.Manager };
        var ownRequest = new LeaveRequest
        {
            Id = 102,
            UserId = 2,
            User = manager,
            LeaveType = LeaveType.Annual,
            StartDate = new DateOnly(2026, 12, 20),
            EndDate = new DateOnly(2026, 12, 21),
            TotalDays = 2,
            Reason = "Personal time",
            Status = LeaveStatus.Pending
        };

        _repoMock.Setup(r => r.GetRequestByIdWithUsersAsync(102, It.IsAny<CancellationToken>())).ReturnsAsync(ownRequest);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ReviewLeaveRequestAsync(102, managerId: 2, approve: true, null));

        _txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReviewLeaveRequestAsync_InsufficientBalance_ThrowsBusinessRuleException()
    {
        var employee = new User { Id = 1, FullName = "Aarav", Email = "emp@test.com", Department = "Eng" };
        var balance = new LeaveBalance { Id = 10, UserId = 1, LeaveType = LeaveType.Casual, TotalAllocatedDays = 6, UsedDays = 5 };
        var request = new LeaveRequest
        {
            Id = 103,
            UserId = 1,
            User = employee,
            LeaveType = LeaveType.Casual,
            StartDate = new DateOnly(2026, 12, 20),
            EndDate = new DateOnly(2026, 12, 22),
            TotalDays = 3,
            Reason = "Wedding",
            Status = LeaveStatus.Pending
        };

        _repoMock.Setup(r => r.GetRequestByIdWithUsersAsync(103, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _repoMock.Setup(r => r.GetBalanceAsync(1, LeaveType.Casual, It.IsAny<CancellationToken>())).ReturnsAsync(balance);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.ReviewLeaveRequestAsync(103, managerId: 2, approve: true, null));

        _txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(LeaveStatus.Approved)]
    [InlineData(LeaveStatus.Rejected)]
    public async Task ReviewLeaveRequestAsync_AlreadyReviewed_ThrowsBusinessRuleException(LeaveStatus existingStatus)
    {
        var employee = new User { Id = 1, FullName = "Aarav", Email = "emp@test.com", Department = "Eng" };
        var request = new LeaveRequest
        {
            Id = 104,
            UserId = 1,
            User = employee,
            LeaveType = LeaveType.Annual,
            StartDate = new DateOnly(2026, 12, 20),
            EndDate = new DateOnly(2026, 12, 21),
            TotalDays = 2,
            Reason = "Break",
            Status = existingStatus
        };

        _repoMock.Setup(r => r.GetRequestByIdWithUsersAsync(104, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.ReviewLeaveRequestAsync(104, managerId: 2, approve: true, null));
    }

    [Fact]
    public async Task CreateLeaveRequestAsync_OverlappingDates_ThrowsBusinessRuleException()
    {
        var employee = new User { Id = 1, FullName = "Aarav", Email = "emp@test.com", Department = "Eng" };
        var balance = new LeaveBalance { Id = 1, UserId = 1, LeaveType = LeaveType.Annual, TotalAllocatedDays = 18, UsedDays = 0 };

        _repoMock.Setup(r => r.GetUserByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        _repoMock.Setup(r => r.GetBalanceAsync(1, LeaveType.Annual, It.IsAny<CancellationToken>())).ReturnsAsync(balance);
        _repoMock.Setup(r => r.HasOverlappingActiveRequestAsync(1, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var dto = new CreateLeaveRequestDto
        {
            LeaveType = LeaveType.Annual,
            StartDate = new DateOnly(2026, 12, 20),
            EndDate = new DateOnly(2026, 12, 22),
            Reason = "Holiday break"
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateLeaveRequestAsync(1, dto));
    }
}
