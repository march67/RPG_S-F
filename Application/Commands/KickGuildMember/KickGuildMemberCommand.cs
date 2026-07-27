namespace BackBase.Application.Commands.KickGuildMember;

using MediatR;

public sealed record KickGuildMemberCommand(Guid CallerUserId, Guid GuildId, Guid TargetUserId) : IRequest;
