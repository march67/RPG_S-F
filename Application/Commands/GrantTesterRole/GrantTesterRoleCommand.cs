namespace BackBase.Application.Commands.GrantTesterRole;

using MediatR;

public sealed record GrantTesterRoleCommand(Guid CallerUserId, Guid TargetUserId) : IRequest;
