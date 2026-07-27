namespace BackBase.Application.Queries.GetGuildById;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetGuildByIdQuery(Guid Id) : IRequest<GuildOutput>;
