using System.Security.Claims;
using BackBase.Application.Authorization;
using BackBase.Application.Constants;
using BackBase.Application.Enums;
using Microsoft.AspNetCore.Authorization;

namespace BackBase.API.Authorization;

public sealed class TesterAccessHandler : AuthorizationHandler<TesterAccessRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TesterAccessRequirement requirement)
    {
        var roleValues = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        var isTester = roleValues.Any(v => string.Equals(v, AppRoles.Tester, StringComparison.Ordinal));
        var isSuperAdmin = RoleHierarchy.GetHighestLevel(roleValues) == RoleLevel.SuperAdmin;

        if (isTester || isSuperAdmin)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
