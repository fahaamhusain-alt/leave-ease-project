using System.Net;
using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.Domain.Exceptions;
using LeaveEase.Api.DTOs;
using LeaveEase.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LeaveEase.Api.Services;

public interface ILeaveService
{
    Task<IReadOnlyList<LeaveBalanceDto>> GetMyBalancesAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequestResponseDto>> GetMyRequestsAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequestResponseDto>> GetTeamRequestsAsync(LeaveStatus? statusFilter, CancellationToken ct = default);
    Task<LeaveRequestResponseDto> CreateLeaveRequestAsync(int userId, CreateLeaveRequestDto dto, CancellationToken ct = default);
    Task<LeaveRequestResponseDto> ReviewLeaveRequestAsync(int requestId, int managerId, bool approve, string? managerComment, CancellationToken ct = default);
}

public sealed class LeaveService(
    ILeaveRepository repository,
    ILogger<LeaveService> logger) : ILeaveService
{
    public async Task<IReadOnlyList<LeaveBalanceDto>> GetMyBalancesAsync(int userId, CancellationToken ct = default)
    {
        var balances = await repository.GetBalancesByUserIdAsync(userId, ct);
        return balances
            .Select(b => new LeaveBalanceDto(
                b.Id,
                b.LeaveType.ToString(),
                b.TotalAllocatedDays,
                b.UsedDays,
                b.RemainingDays))
            .ToList();
    }

    public async Task<IReadOnlyList<LeaveRequestResponseDto>> GetMyRequestsAsync(int userId, CancellationToken ct = default)
    {
        var requests = await repository.GetRequestsByUserIdAsync(userId, ct);
        return requests.Select(ToResponseDto).ToList();
    }

    public async Task<IReadOnlyList<LeaveRequestResponseDto>> GetTeamRequestsAsync(LeaveStatus? statusFilter, CancellationToken ct = default)
    {
        var requests = await repository.GetTeamRequestsAsync(statusFilter, ct);
        return requests.Select(ToResponseDto).ToList();
    }

    public async Task<LeaveRequestResponseDto> CreateLeaveRequestAsync(int userId, CreateLeaveRequestDto dto, CancellationToken ct = default)
    {
        var user = await repository.GetUserByIdAsync(userId, ct)
            ?? throw new NotFoundException("User account was not found.");

        if (dto.EndDate < dto.StartDate)
        {
            throw new BusinessRuleException("End date cannot be earlier than start date.");
        }

        var totalDays = dto.EndDate.DayNumber - dto.StartDate.DayNumber + 1;

        var balance = await repository.GetBalanceAsync(userId, dto.LeaveType, ct)
            ?? throw new BusinessRuleException($"No {dto.LeaveType} leave balance is configured for your account.");

        if (balance.RemainingDays < totalDays)
        {
            throw new BusinessRuleException(
                $"Insufficient {dto.LeaveType} leave balance. Requested {totalDays} day(s), but only {balance.RemainingDays} day(s) remain.");
        }

        var hasOverlap = await repository.HasOverlappingActiveRequestAsync(userId, dto.StartDate, dto.EndDate, ct);
        if (hasOverlap)
        {
            throw new BusinessRuleException("You already have a pending or approved leave request overlapping these dates.");
        }

        var leaveRequest = new LeaveRequest
        {
            UserId = userId,
            LeaveType = dto.LeaveType,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TotalDays = totalDays,
            Reason = dto.Reason.Trim(),
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            RowVersion = Guid.NewGuid().ToByteArray()
        };

        await repository.AddLeaveRequestAsync(leaveRequest, ct);
        await repository.SaveChangesAsync(ct);

        leaveRequest.User = user;
        logger.LogInformation(
            "LeaveRequest {RequestId} created by UserId {UserId} for {TotalDays} day(s) of {LeaveType}.",
            leaveRequest.Id, userId, totalDays, dto.LeaveType);

        return ToResponseDto(leaveRequest);
    }

    public async Task<LeaveRequestResponseDto> ReviewLeaveRequestAsync(
        int requestId,
        int managerId,
        bool approve,
        string? managerComment,
        CancellationToken ct = default)
    {
        await using var transaction = await repository.BeginTransactionAsync(ct);

        var request = await repository.GetRequestByIdWithUsersAsync(requestId, ct)
            ?? throw new NotFoundException($"Leave request #{requestId} was not found.");

        // Defense-in-depth alongside [Authorize(Roles = "Manager")]:
        // Even a Manager cannot approve or reject their own leave request.
        if (request.UserId == managerId)
        {
            logger.LogWarning("Self-review blocked: UserId {ManagerId} attempted to review own LeaveRequest {RequestId}.", managerId, requestId);
            throw new ForbiddenException("You cannot approve or reject your own leave request.");
        }

        if (request.Status != LeaveStatus.Pending)
        {
            throw new BusinessRuleException(
                $"Leave request #{requestId} has already been {request.Status.ToString().ToLowerInvariant()}.",
                HttpStatusCode.Conflict);
        }

        if (approve)
        {
            var balance = await repository.GetBalanceAsync(request.UserId, request.LeaveType, ct)
                ?? throw new BusinessRuleException($"No {request.LeaveType} leave balance found for employee.");

            if (balance.RemainingDays < request.TotalDays)
            {
                throw new BusinessRuleException(
                    $"Insufficient {request.LeaveType} balance for approval. Required: {request.TotalDays} day(s), remaining: {balance.RemainingDays} day(s).");
            }

            balance.UsedDays += request.TotalDays;
            balance.RowVersion = Guid.NewGuid().ToByteArray();
            request.Status = LeaveStatus.Approved;
        }
        else
        {
            request.Status = LeaveStatus.Rejected;
        }

        var reviewer = await repository.GetUserByIdAsync(managerId, ct);
        request.ReviewedByUserId = managerId;
        request.ReviewedAt = DateTime.UtcNow;
        request.ManagerComment = string.IsNullOrWhiteSpace(managerComment) ? null : managerComment.Trim();
        request.RowVersion = Guid.NewGuid().ToByteArray();

        try
        {
            await repository.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(ct);
            logger.LogWarning(ex, "Concurrency conflict while reviewing LeaveRequest {RequestId}.", requestId);
            throw new BusinessRuleException(
                "This leave request or balance was modified concurrently. Please refresh and try again.",
                HttpStatusCode.Conflict);
        }

        request.ReviewedByUser = reviewer;
        logger.LogInformation(
            "LeaveRequest {RequestId} {Decision} by ManagerId {ManagerId} in a single EF Core transaction.",
            requestId, request.Status, managerId);

        return ToResponseDto(request);
    }

    private static LeaveRequestResponseDto ToResponseDto(LeaveRequest request)
        => new(
            request.Id,
            request.UserId,
            request.User.FullName,
            request.User.Email,
            request.User.Department,
            request.LeaveType.ToString(),
            request.StartDate,
            request.EndDate,
            request.TotalDays,
            request.Reason,
            request.Status.ToString(),
            request.ManagerComment,
            request.ReviewedByUser?.FullName,
            request.ReviewedAt,
            request.CreatedAt);
}
