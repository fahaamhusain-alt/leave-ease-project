using System.ComponentModel.DataAnnotations;

namespace LeaveEase.Api.DTOs;

public sealed record LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid corporate email address.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    public string FullName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid corporate email address.")]
    [MaxLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Department must be between 2 and 80 characters.")]
    public string Department { get; init; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record UserInfoDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    string Department);

public sealed record LoginResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserInfoDto User);
