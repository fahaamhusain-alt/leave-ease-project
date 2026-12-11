using LeaveEase.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace LeaveEase.Api.Repositories;

public interface ILeaveRepository
{
    Task<User?> GetUserByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetUserByIdAsync(int userId, CancellationToken ct = default);
    Task AddUserAsync(User user, CancellationToken ct = default);
    Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveBalance>> GetBalancesByUserIdAsync(int userId, CancellationToken ct = default);
    Task<LeaveBalance?> GetBalanceAsync(int userId, LeaveType leaveType, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequest>> GetRequestsByUserIdAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequest>> GetTeamRequestsAsync(LeaveStatus? statusFilter, CancellationToken ct = default);
    Task<LeaveRequest?> GetRequestByIdWithUsersAsync(int requestId, CancellationToken ct = default);
    Task<bool> HasOverlappingActiveRequestAsync(int userId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);
    Task AddLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
