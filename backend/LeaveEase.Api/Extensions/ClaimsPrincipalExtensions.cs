using System.Security.Claims;
using LeaveEase.Api.Domain.Exceptions;

namespace LeaveEase.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!int.TryParse(rawId, out var userId))
        {
            throw new UnauthorizedException("Invalid user identity claim.");
        }

        return userId;
    }
}
