using LeaveEase.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeaveEase.Api.Data;

/// <summary>
/// EF Core DbContext implementing LeaveEase's normalized 3-table schema:
/// Users -> LeaveBalances and Users -> LeaveRequests.
/// </summary>
public sealed class LeaveEaseDbContext(DbContextOptions<LeaveEaseDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(u => u.Department).IsRequired().HasMaxLength(80);
            entity.Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        });

        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.ToTable("LeaveBalances");
            entity.HasKey(b => b.Id);
            entity.HasIndex(b => new { b.UserId, b.LeaveType }).IsUnique();

            entity.Property(b => b.LeaveType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(b => b.RowVersion)
                .IsConcurrencyToken()
                .IsRequired();

            entity.HasOne(b => b.User)
                .WithMany(u => u.LeaveBalances)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequests");
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => new { r.UserId, r.Status });
            entity.HasIndex(r => new { r.Status, r.CreatedAt });

            entity.Property(r => r.LeaveType)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(r => r.Reason).IsRequired().HasMaxLength(500);
            entity.Property(r => r.ManagerComment).HasMaxLength(500);
            entity.Property(r => r.RowVersion)
                .IsConcurrencyToken()
                .IsRequired();

            entity.HasOne(r => r.User)
                .WithMany(u => u.LeaveRequests)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.ReviewedByUser)
                .WithMany(u => u.ReviewedLeaveRequests)
                .HasForeignKey(r => r.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
