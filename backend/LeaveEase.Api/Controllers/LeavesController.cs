using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.DTOs;
using LeaveEase.Api.Extensions;
using LeaveEase.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveEase.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class LeavesController(ILeaveService leaveService) : ControllerBase
{
    [HttpGet("balances")]
    [Authorize(Roles = "Employee,Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<LeaveBalanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LeaveBalanceDto>>> GetMyBalances(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var balances = await leaveService.GetMyBalancesAsync(userId, ct);
        return Ok(balances);
    }

    [HttpGet("my-requests")]
    [Authorize(Roles = "Employee,Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<LeaveRequestResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestResponseDto>>> GetMyRequests(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var requests = await leaveService.GetMyRequestsAsync(userId, ct);
        return Ok(requests);
    }

    [HttpPost("requests")]
    [Authorize(Roles = "Employee,Manager")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LeaveRequestResponseDto>> CreateLeaveRequest(
        [FromBody] CreateLeaveRequestDto dto,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        var created = await leaveService.CreateLeaveRequestAsync(userId, dto, ct);
        return CreatedAtAction(nameof(GetMyRequests), new { id = created.Id }, created);
    }

    /// <summary>
    /// Manager-only endpoint to inspect team leave requests.
    /// </summary>
    [HttpGet("team-requests")]
    [Authorize(Roles = "Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<LeaveRequestResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestResponseDto>>> GetTeamRequests(
        [FromQuery] LeaveStatus? status,
        CancellationToken ct)
    {
        var requests = await leaveService.GetTeamRequestsAsync(status, ct);
        return Ok(requests);
    }

    /// <summary>
    /// Manager-only endpoint: approves a pending request and deducts leave balance in a single EF Core transaction.
    /// </summary>
    [HttpPost("requests/{id:int}/approve")]
    [Authorize(Roles = "Manager")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> ApproveRequest(
        int id,
        [FromBody] ReviewLeaveRequestDto? dto,
        CancellationToken ct)
    {
        var managerId = User.GetUserId();
        var updated = await leaveService.ReviewLeaveRequestAsync(id, managerId, approve: true, dto?.ManagerComment, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Manager-only endpoint: rejects a pending leave request.
    /// </summary>
    [HttpPost("requests/{id:int}/reject")]
    [Authorize(Roles = "Manager")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> RejectRequest(
        int id,
        [FromBody] ReviewLeaveRequestDto? dto,
        CancellationToken ct)
    {
        var managerId = User.GetUserId();
        var updated = await leaveService.ReviewLeaveRequestAsync(id, managerId, approve: false, dto?.ManagerComment, ct);
        return Ok(updated);
    }
}
