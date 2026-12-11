using LeaveEase.Api.Data;
using LeaveEase.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LeaveEase.Api.Repositories;

public sealed class LeaveRepository(LeaveEaseDbContext dbContext) : ILeaveRepository
{
    public Task<User?> GetUserByEmailAsync(string email, CancellationToken ct = default)
        => dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.Trim().ToLower(), ct);

    public Task<User?> GetUserByIdAsync(int userId, CancellationToken ct = default)
        => dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task AddUserAsync(User user, CancellationToken ct = default)
        => await dbContext.Users.AddAsync(user, ct);

    public async Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances, CancellationToken ct = default)
        => await dbContext.LeaveBalances.AddRangeAsync(balances, ct);

    public async Task<IReadOnlyList<LeaveBalance>> GetBalancesByUserIdAsync(int userId, CancellationToken ct = default)
        => await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderBy(b => b.LeaveType)
            .ToListAsync(ct);

    public Task<LeaveBalance?> GetBalanceAsync(int userId, LeaveType leaveType, CancellationToken ct = default)
        => dbContext.LeaveBalances
            .FirstOrDefaultAsync(b => b.UserId == userId && b.LeaveType == leaveType, ct);

    public async Task<IReadOnlyList<LeaveRequest>> GetRequestsByUserIdAsync(int userId, CancellationToken ct = default)
        => await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.ReviewedByUser)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LeaveRequest>> GetTeamRequestsAsync(LeaveStatus? statusFilter, CancellationToken ct = default)
    {
        var query = dbContext.LeaveRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.ReviewedByUser)
            .AsQueryable();

        if (statusFilter.HasValue)
        {
            query = query.Where(r => r.Status == statusFilter.Value);
        }

        return await query
            .OrderBy(r => r.Status == LeaveStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
    }

    public Task<LeaveRequest?> GetRequestByIdWithUsersAsync(int requestId, CancellationToken ct = default)
        => dbContext.LeaveRequests
            .Include(r => r.User)
            .Include(r => r.ReviewedByUser)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct);

    public Task<bool> HasOverlappingActiveRequestAsync(int userId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
        => dbContext.LeaveRequests.AnyAsync(
            r => r.UserId == userId
                 && r.Status != LeaveStatus.Rejected
                 && r.StartDate <= endDate
                 && r.EndDate >= startDate,
            ct);

    public async Task AddLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default)
        => await dbContext.LeaveRequests.AddAsync(request, ct);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => dbContext.Database.BeginTransactionAsync(ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);
}
