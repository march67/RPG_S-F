namespace BackBase.Application.Commands.TransferChief;

using MediatR;

public sealed record TransferChiefCommand(Guid CallerUserId, Guid GuildId, Guid NewChiefUserId) : IRequest;
