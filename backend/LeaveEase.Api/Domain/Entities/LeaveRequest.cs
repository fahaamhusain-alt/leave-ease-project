using System.ComponentModel.DataAnnotations;

namespace LeaveEase.Api.Domain.Entities;

public sealed class LeaveRequest
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public LeaveType LeaveType { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    [Range(1, 365)]
    public int TotalDays { get; set; }

    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

    [MaxLength(500)]
    public string? ManagerComment { get; set; }

    public int? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ConcurrencyCheck]
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();

    public User User { get; set; } = null!;
    public User? ReviewedByUser { get; set; }
}
