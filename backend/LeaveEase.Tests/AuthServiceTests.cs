using System.Net;
using LeaveEase.Api.Configuration;
using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.Domain.Exceptions;
using LeaveEase.Api.DTOs;
using LeaveEase.Api.Repositories;
using LeaveEase.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace LeaveEase.Tests;

public sealed class AuthServiceTests
{
    private readonly Mock<ILeaveRepository> _repoMock = new();
    private readonly Mock<IDbContextTransaction> _txMock = new();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _repoMock.Setup(r => r.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_txMock.Object);

        var tokenService = new TokenService(Options.Create(new JwtSettings
        {
            Issuer = "LeaveEase.Api",
            Audience = "LeaveEase.Client",
            SigningKey = "Unit-Test-Signing-Key-At-Least-32-Characters!",
            ExpiryMinutes = 60
        }));

        _sut = new AuthService(_repoMock.Object, _hasher, tokenService, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsJwtAndUser()
    {
        var user = new User
        {
            Id = 7,
            FullName = "Aarav Sharma",
            Email = "employee@leaveease.com",
            Role = UserRole.Employee,
            Department = "Engineering"
        };
        user.PasswordHash = _hasher.HashPassword(user, "Employee@123");

        _repoMock.Setup(r => r.GetUserByEmailAsync("employee@leaveease.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var response = await _sut.LoginAsync(new LoginRequest
        {
            Email = "employee@leaveease.com",
            Password = "Employee@123"
        });

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal("Employee", response.User.Role);
        Assert.Equal("Aarav Sharma", response.User.FullName);
    }

    [Fact]
    public async Task LoginAsync_InvalidPassword_ThrowsUnauthorizedException()
    {
        var user = new User
        {
            Id = 7,
            FullName = "Aarav Sharma",
            Email = "employee@leaveease.com",
            Role = UserRole.Employee,
            Department = "Engineering"
        };
        user.PasswordHash = _hasher.HashPassword(user, "Employee@123");

        _repoMock.Setup(r => r.GetUserByEmailAsync("employee@leaveease.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest
            {
                Email = "employee@leaveease.com",
                Password = "WrongPassword"
            }));
    }

    [Fact]
    public async Task RegisterAsync_NewEmail_CreatesEmployeeWithDefaultBalancesAndReturnsJwt()
    {
        User? addedUser = null;
        List<LeaveBalance>? addedBalances = null;

        _repoMock.Setup(r => r.GetUserByEmailAsync("rohan@leaveease.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _repoMock.Setup(r => r.AddUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => addedUser = u)
            .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.AddLeaveBalancesAsync(It.IsAny<IEnumerable<LeaveBalance>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<LeaveBalance>, CancellationToken>((b, _) => addedBalances = b.ToList())
            .Returns(Task.CompletedTask);

        var response = await _sut.RegisterAsync(new RegisterRequest
        {
            FullName = "Rohan Verma",
            Email = "  Rohan@LeaveEase.com ",
            Department = "Engineering",
            Password = "Password@123"
        });

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.Equal("Employee", response.User.Role);
        Assert.Equal("rohan@leaveease.com", response.User.Email);
        Assert.NotNull(addedUser);
        Assert.Equal(UserRole.Employee, addedUser!.Role);
        Assert.NotNull(addedBalances);
        Assert.Equal(3, addedBalances!.Count);
        _txMock.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ThrowsConflictBusinessRuleException()
    {
        _repoMock.Setup(r => r.GetUserByEmailAsync("employee@leaveease.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = 1, Email = "employee@leaveease.com" });

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.RegisterAsync(new RegisterRequest
            {
                FullName = "Duplicate User",
                Email = "employee@leaveease.com",
                Department = "Engineering",
                Password = "Password@123"
            }));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        _repoMock.Verify(r => r.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
