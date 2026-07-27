namespace BackBase.Application.Commands.LeaveGuild;

using MediatR;

public sealed record LeaveGuildCommand(Guid CallerUserId, Guid GuildId) : IRequest;
