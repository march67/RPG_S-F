namespace BackBase.Application.Commands.InviteGuildMember;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record InviteGuildMemberCommand(Guid CallerUserId, Guid GuildId, string Pseudo)
    : IRequest<GuildMemberOutput>;
