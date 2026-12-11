using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LeaveEase.Api.Domain.Entities;

public sealed class LeaveBalance
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public LeaveType LeaveType { get; set; }

    [Range(0, 365)]
    public int TotalAllocatedDays { get; set; }

    [Range(0, 365)]
    public int UsedDays { get; set; }

    [NotMapped]
    public int RemainingDays => TotalAllocatedDays - UsedDays;

    [ConcurrencyCheck]
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();

    public User User { get; set; } = null!;
}
