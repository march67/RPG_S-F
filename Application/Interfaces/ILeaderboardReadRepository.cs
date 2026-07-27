namespace BackBase.Application.Interfaces;

using BackBase.Application.DTOs.Output;

public interface ILeaderboardReadRepository
{
    Task<PagedResult<LeaderboardTopEntryOutput>> GetTopAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
