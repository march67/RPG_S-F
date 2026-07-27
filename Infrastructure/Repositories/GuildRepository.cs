namespace BackBase.Infrastructure.Repositories;

using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class GuildRepository : IGuildRepository
{
    private readonly AppDbContext _dbContext;

    public GuildRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guild?> GetByIdWithMembersAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Guilds
            .Include(g => g.Memberships)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Guild?> GetByUserIdWithMembersAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Guilds
            .Include(g => g.Memberships)
            .Where(g => g.Memberships.Any(m => m.UserId == userId))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExistsByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Guilds
            .AnyAsync(g => g.NormalizedName == normalizedName, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> IsUserInAnyGuildAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.GuildMemberships
            .AsNoTracking()
            .AnyAsync(m => m.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> IsUserInGuildAsync(Guid userId, Guid guildId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.GuildMemberships
            .AsNoTracking()
            .AnyAsync(m => m.UserId == userId && m.GuildId == guildId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task AddAsync(Guild guild, CancellationToken cancellationToken = default)
    {
        await _dbContext.Guilds
            .AddAsync(guild, cancellationToken)
            .ConfigureAwait(false);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Remove(Guild guild) => _dbContext.Guilds.Remove(guild);

    private Task SaveChangesAsync(CancellationToken cancellationToken) =>
        DbUpdateExceptionTranslator.SaveChangesAsync(_dbContext, cancellationToken);
}
