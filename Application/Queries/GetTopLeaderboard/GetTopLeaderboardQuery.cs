namespace BackBase.Application.Queries.GetTopLeaderboard;

using BackBase.Application.DTOs.Output;
using MediatR;

public sealed record GetTopLeaderboardQuery(int Page, int PageSize) : IRequest<PagedResult<LeaderboardTopEntryOutput>>;
