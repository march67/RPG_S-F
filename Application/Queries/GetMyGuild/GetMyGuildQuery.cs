namespace BackBase.Application.Queries.GetMyGuild;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetMyGuildQuery(Guid UserId) : IRequest<GuildOutput>;
