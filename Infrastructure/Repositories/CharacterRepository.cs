namespace BackBase.Infrastructure.Repositories;

using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

public sealed class CharacterRepository : ICharacterRepository
{
    private readonly AppDbContext _dbContext;

    public CharacterRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Character?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByIdWithQuestsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Include(c => c.Quests)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByUserIdWithQuestsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Include(c => c.Quests)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByUserIdWithItemsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByUserIdWithItemsAndQuestsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Include(c => c.Items)
            .Include(c => c.Quests)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Character?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .AnyAsync(c => c.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExistsByNameAsync(string normalizedName, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .AnyAsync(c => c.NormalizedName == normalizedName, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Guid?> GetUserIdByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Characters
            .Where(c => c.NormalizedName == normalizedName)
            .Select(c => (Guid?)c.UserId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<LeaderboardWindow?> GetEloLeaderboardWindowAsync(
        Guid callerUserId, int window, CancellationToken cancellationToken = default)
    {
        var anchor = await _dbContext.Characters
            .Where(c => c.UserId == callerUserId)
            .Select(c => new { c.Id, c.Elo })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (anchor is null)
            return null;

        Expression<Func<Character, bool>> rankedAbove =
            c => c.Elo > anchor.Elo || (c.Elo == anchor.Elo && c.Id < anchor.Id);

        var callerRank = await _dbContext.Characters
            .CountAsync(rankedAbove, cancellationToken)
            .ConfigureAwait(false) + 1;

        var above = await _dbContext.Characters
            .Where(rankedAbove)
            .OrderBy(c => c.Elo)
            .ThenByDescending(c => c.Id)
            .Take(window)
            .Select(c => new LeaderboardRow(c.Id, c.UserId, c.Name, c.Level, c.Elo))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        above.Reverse();

        var selfAndBelow = await _dbContext.Characters
            .Where(c => c.Elo < anchor.Elo || (c.Elo == anchor.Elo && c.Id >= anchor.Id))
            .OrderByDescending(c => c.Elo)
            .ThenBy(c => c.Id)
            .Take(window + 1)
            .Select(c => new LeaderboardRow(c.Id, c.UserId, c.Name, c.Level, c.Elo))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var userIds = above.Concat(selfAndBelow).Select(r => r.UserId).ToList();
        var guildByUser = await _dbContext.GuildMemberships
            .AsNoTracking()
            .Where(m => userIds.Contains(m.UserId))
            .Join(_dbContext.Guilds, m => m.GuildId, g => g.Id, (m, g) => new { m.UserId, GuildId = g.Id, g.Name })
            .ToDictionaryAsync(x => x.UserId, x => (x.GuildId, x.Name), cancellationToken)
            .ConfigureAwait(false);

        var ordered = new List<LeaderboardEntry>(above.Count + selfAndBelow.Count);
        var rank = callerRank - above.Count;
        foreach (var row in above.Concat(selfAndBelow))
        {
            Guid? guildId = null;
            string? guildName = null;
            if (guildByUser.TryGetValue(row.UserId, out var guild))
            {
                guildId = guild.GuildId;
                guildName = guild.Name;
            }

            ordered.Add(new LeaderboardEntry(row.Id, row.Name, row.Level, row.Elo, rank, row.Id == anchor.Id, guildId, guildName));
            rank++;
        }

        return new LeaderboardWindow(callerRank, window, ordered);
    }

    public async Task AddAsync(Character character, CancellationToken cancellationToken = default)
    {
        await _dbContext.Characters
            .AddAsync(character, cancellationToken)
            .ConfigureAwait(false);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(Character character, CancellationToken cancellationToken = default)
    {
        _dbContext.Characters.Update(character);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task SaveChangesAsync(CancellationToken cancellationToken) =>
        DbUpdateExceptionTranslator.SaveChangesAsync(_dbContext, cancellationToken);

    private readonly record struct LeaderboardRow(Guid Id, Guid UserId, string Name, int Level, int Elo);
}
