using System.Net;
using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.Domain.Exceptions;
using LeaveEase.Api.DTOs;
using LeaveEase.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace LeaveEase.Api.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<UserInfoDto> GetCurrentUserAsync(int userId, CancellationToken ct = default);
}

public sealed class AuthService(
    ILeaveRepository repository,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService,
    ILogger<AuthService> logger) : IAuthService
{
    private static readonly (LeaveType Type, int AllocatedDays)[] DefaultLeaveAllocations =
    [
        (LeaveType.Annual, 18),
        (LeaveType.Sick, 10),
        (LeaveType.Casual, 6)
    ];

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await repository.GetUserByEmailAsync(request.Email, ct);
        if (user is null)
        {
            logger.LogWarning("Login attempt failed: unknown account.");
            throw new UnauthorizedException("Invalid email or password.");
        }

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Login attempt failed for UserId {UserId}: invalid credentials.", user.Id);
            throw new UnauthorizedException("Invalid email or password.");
        }

        var (token, expiresAtUtc) = tokenService.GenerateToken(user);
        logger.LogInformation("UserId {UserId} authenticated with role {Role}.", user.Id, user.Role);

        return new LoginResponse(
            token,
            expiresAtUtc,
            ToUserInfoDto(user));
    }

    public async Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();
        var department = request.Department.Trim();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(department))
        {
            throw new BusinessRuleException("Full name and department cannot be empty or whitespace.");
        }

        var existingUser = await repository.GetUserByEmailAsync(normalizedEmail, ct);
        if (existingUser is not null)
        {
            throw new BusinessRuleException(
                "An account with this corporate email already exists.",
                HttpStatusCode.Conflict);
        }

        // Public self-registration always assigns Employee role to prevent privilege escalation.
        var user = new User
        {
            FullName = fullName,
            Email = normalizedEmail,
            Role = UserRole.Employee,
            Department = department,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await using var transaction = await repository.BeginTransactionAsync(ct);

        await repository.AddUserAsync(user, ct);
        await repository.SaveChangesAsync(ct);

        var defaultBalances = DefaultLeaveAllocations
            .Select(item => new LeaveBalance
            {
                UserId = user.Id,
                LeaveType = item.Type,
                TotalAllocatedDays = item.AllocatedDays,
                UsedDays = 0
            });

        await repository.AddLeaveBalancesAsync(defaultBalances, ct);
        await repository.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var (token, expiresAtUtc) = tokenService.GenerateToken(user);
        logger.LogInformation("New Employee account registered with UserId {UserId}.", user.Id);

        return new LoginResponse(
            token,
            expiresAtUtc,
            ToUserInfoDto(user));
    }

    public async Task<UserInfoDto> GetCurrentUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await repository.GetUserByIdAsync(userId, ct)
            ?? throw new NotFoundException($"User {userId} was not found.");

        return ToUserInfoDto(user);
    }

    private static UserInfoDto ToUserInfoDto(User user)
        => new(user.Id, user.FullName, user.Email, user.Role.ToString(), user.Department);
}
