namespace BackBase.Application.Queries.GetTopLeaderboard;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class GetTopLeaderboardQueryHandler : IRequestHandler<GetTopLeaderboardQuery, PagedResult<LeaderboardTopEntryOutput>>
{
    private readonly ILeaderboardReadRepository _leaderboardReadRepository;

    public GetTopLeaderboardQueryHandler(ILeaderboardReadRepository leaderboardReadRepository)
    {
        _leaderboardReadRepository = leaderboardReadRepository;
    }

    public async Task<PagedResult<LeaderboardTopEntryOutput>> Handle(GetTopLeaderboardQuery request, CancellationToken cancellationToken)
    {
        return await _leaderboardReadRepository
            .GetTopAsync(request.Page, request.PageSize, cancellationToken)
            .ConfigureAwait(false);
    }
}
