using System.ComponentModel.DataAnnotations;
using LeaveEase.Api.Domain.Entities;

namespace LeaveEase.Api.DTOs;

public sealed record LeaveBalanceDto(
    int Id,
    string LeaveType,
    int TotalAllocatedDays,
    int UsedDays,
    int RemainingDays);

public sealed record CreateLeaveRequestDto : IValidatableObject
{
    [Required]
    public LeaveType LeaveType { get; init; }

    [Required]
    public DateOnly StartDate { get; init; }

    [Required]
    public DateOnly EndDate { get; init; }

    [Required(ErrorMessage = "Please provide a reason for your leave.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Reason must be between 5 and 500 characters.")]
    public string Reason { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult(
                "End date cannot be earlier than start date.",
                new[] { nameof(EndDate) });
        }

        var days = EndDate.DayNumber - StartDate.DayNumber + 1;
        if (days > 60)
        {
            yield return new ValidationResult(
                "A single leave request cannot exceed 60 consecutive days.",
                new[] { nameof(EndDate) });
        }

        if (string.IsNullOrWhiteSpace(Reason))
        {
            yield return new ValidationResult(
                "Reason cannot be empty or whitespace.",
                new[] { nameof(Reason) });
        }
    }
}

public sealed record ReviewLeaveRequestDto
{
    [StringLength(500, ErrorMessage = "Manager comment cannot exceed 500 characters.")]
    public string? ManagerComment { get; init; }
}

public sealed record LeaveRequestResponseDto(
    int Id,
    int UserId,
    string EmployeeName,
    string EmployeeEmail,
    string Department,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    string Reason,
    string Status,
    string? ManagerComment,
    string? ReviewedByName,
    DateTime? ReviewedAt,
    DateTime CreatedAt);
