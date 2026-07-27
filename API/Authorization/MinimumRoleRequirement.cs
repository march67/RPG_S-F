using BackBase.Application.Enums;
using Microsoft.AspNetCore.Authorization;

namespace BackBase.API.Authorization;

public sealed record MinimumRoleRequirement(RoleLevel MinimumLevel) : IAuthorizationRequirement;
