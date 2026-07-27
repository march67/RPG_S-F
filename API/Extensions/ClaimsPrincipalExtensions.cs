using System.Security.Claims;
using BackBase.Application.Constants;
using BackBase.Application.Exceptions;

namespace BackBase.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid RequireUserId(this ClaimsPrincipal principal)
    {
        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            throw new AuthenticationException(AuthErrorMessages.MissingOrInvalidUserIdClaim);

        return userId;
    }
}
