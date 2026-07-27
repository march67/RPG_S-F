namespace BackBase.Application.Queries.GetLeaderboard;

using BackBase.Application.DTOs.Output;
using MediatR;

public record GetLeaderboardQuery(Guid UserId, int? Window) : IRequest<LeaderboardOutput>;
