using LeaveEase.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeaveEase.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(LeaveEaseDbContext dbContext, IPasswordHasher<User> passwordHasher, CancellationToken ct = default)
    {
        if (await dbContext.Users.AnyAsync(ct))
        {
            return;
        }

        var employee1 = new User
        {
            FullName = "Aarav Sharma",
            Email = "employee@leaveease.com",
            Role = UserRole.Employee,
            Department = "Engineering",
            CreatedAt = DateTime.UtcNow.AddMonths(-6)
        };
        employee1.PasswordHash = passwordHasher.HashPassword(employee1, "Employee@123");

        var employee2 = new User
        {
            FullName = "Priya Nair",
            Email = "priya@leaveease.com",
            Role = UserRole.Employee,
            Department = "Product Design",
            CreatedAt = DateTime.UtcNow.AddMonths(-4)
        };
        employee2.PasswordHash = passwordHasher.HashPassword(employee2, "Employee@123");

        var manager = new User
        {
            FullName = "Vikram Mehta",
            Email = "manager@leaveease.com",
            Role = UserRole.Manager,
            Department = "Engineering",
            CreatedAt = DateTime.UtcNow.AddYears(-1)
        };
        manager.PasswordHash = passwordHasher.HashPassword(manager, "Manager@123");

        await dbContext.Users.AddRangeAsync(new[] { employee1, employee2, manager }, ct);
        await dbContext.SaveChangesAsync(ct);

        var balances = new List<LeaveBalance>
        {
            // Aarav Sharma balances
            new() { UserId = employee1.Id, LeaveType = LeaveType.Annual, TotalAllocatedDays = 18, UsedDays = 3 },
            new() { UserId = employee1.Id, LeaveType = LeaveType.Sick, TotalAllocatedDays = 10, UsedDays = 1 },
            new() { UserId = employee1.Id, LeaveType = LeaveType.Casual, TotalAllocatedDays = 6, UsedDays = 0 },

            // Priya Nair balances
            new() { UserId = employee2.Id, LeaveType = LeaveType.Annual, TotalAllocatedDays = 18, UsedDays = 2 },
            new() { UserId = employee2.Id, LeaveType = LeaveType.Sick, TotalAllocatedDays = 10, UsedDays = 0 },
            new() { UserId = employee2.Id, LeaveType = LeaveType.Casual, TotalAllocatedDays = 6, UsedDays = 1 },

            // Vikram Mehta (Manager) balances
            new() { UserId = manager.Id, LeaveType = LeaveType.Annual, TotalAllocatedDays = 20, UsedDays = 4 },
            new() { UserId = manager.Id, LeaveType = LeaveType.Sick, TotalAllocatedDays = 10, UsedDays = 0 },
            new() { UserId = manager.Id, LeaveType = LeaveType.Casual, TotalAllocatedDays = 6, UsedDays = 1 }
        };

        await dbContext.LeaveBalances.AddRangeAsync(balances, ct);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var requests = new List<LeaveRequest>
        {
            new()
            {
                UserId = employee1.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(-20),
                EndDate = today.AddDays(-18),
                TotalDays = 3,
                Reason = "Family trip to Jaipur",
                Status = LeaveStatus.Approved,
                ManagerComment = "Approved. Enjoy your trip!",
                ReviewedByUserId = manager.Id,
                ReviewedAt = DateTime.UtcNow.AddDays(-22),
                CreatedAt = DateTime.UtcNow.AddDays(-24)
            },
            new()
            {
                UserId = employee1.Id,
                LeaveType = LeaveType.Sick,
                StartDate = today.AddDays(-8),
                EndDate = today.AddDays(-8),
                TotalDays = 1,
                Reason = "Dental appointment and recovery",
                Status = LeaveStatus.Approved,
                ManagerComment = "Take care.",
                ReviewedByUserId = manager.Id,
                ReviewedAt = DateTime.UtcNow.AddDays(-9),
                CreatedAt = DateTime.UtcNow.AddDays(-9)
            },
            new()
            {
                UserId = employee1.Id,
                LeaveType = LeaveType.Casual,
                StartDate = today.AddDays(5),
                EndDate = today.AddDays(6),
                TotalDays = 2,
                Reason = "Attending sister's convocation ceremony",
                Status = LeaveStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-12)
            },
            new()
            {
                UserId = employee2.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(10),
                EndDate = today.AddDays(12),
                TotalDays = 3,
                Reason = "Year-end vacation break",
                Status = LeaveStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-5)
            }
        };

        await dbContext.LeaveRequests.AddRangeAsync(requests, ct);
        await dbContext.SaveChangesAsync(ct);
    }
}
