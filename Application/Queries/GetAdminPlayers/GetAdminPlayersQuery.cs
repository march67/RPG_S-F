namespace BackBase.Application.Queries.GetAdminPlayers;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetAdminPlayersQuery(int Page, int PageSize, string? Search) : IRequest<PagedResult<AdminPlayerOutput>>;
