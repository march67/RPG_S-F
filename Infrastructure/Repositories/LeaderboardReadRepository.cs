namespace BackBase.Infrastructure.Repositories;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class LeaderboardReadRepository : ILeaderboardReadRepository
{
    private readonly AppDbContext _dbContext;

    public LeaderboardReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<LeaderboardTopEntryOutput>> GetTopAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var realCount = await _dbContext.Characters.CountAsync(cancellationToken).ConfigureAwait(false);
        var totalCount = Math.Min(realCount, LeaderboardConstants.MaxTopDepth);

        var skip = (page - 1) * pageSize;
        if (skip >= LeaderboardConstants.MaxTopDepth)
            return new PagedResult<LeaderboardTopEntryOutput>([], page, pageSize, totalCount);

        var take = Math.Min(pageSize, LeaderboardConstants.MaxTopDepth - skip);

        var rows = await _dbContext.Characters
            .OrderByDescending(c => c.Elo)
            .ThenBy(c => c.Id)
            .Skip(skip)
            .Take(take)
            .Select(c => new { c.Id, c.Name, c.Level, c.Elo })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows
            .Select((r, i) => new LeaderboardTopEntryOutput(skip + i + 1, r.Id, r.Name, r.Level, r.Elo))
            .ToList();

        return new PagedResult<LeaderboardTopEntryOutput>(items, page, pageSize, totalCount);
    }
}
