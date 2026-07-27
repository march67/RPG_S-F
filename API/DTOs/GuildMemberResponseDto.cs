using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record GuildMemberResponseDto(Guid MembershipId, Guid UserId, GuildRole Role, DateTime JoinedAt);
