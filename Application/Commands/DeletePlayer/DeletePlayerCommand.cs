namespace BackBase.Application.Commands.DeletePlayer;

using MediatR;

public sealed record DeletePlayerCommand(Guid CallerUserId, Guid TargetUserId) : IRequest;
