namespace BackBase.Application.Commands.RevokeTesterRole;

using MediatR;

public sealed record RevokeTesterRoleCommand(Guid CallerUserId, Guid TargetUserId) : IRequest;
