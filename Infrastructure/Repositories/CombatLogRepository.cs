namespace BackBase.Infrastructure.Repositories;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class CombatLogRepository : ICombatLogRepository, ICombatLogReadRepository
{
    private readonly AppDbContext _dbContext;

    public CombatLogRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(CombatLog log, CancellationToken cancellationToken = default)
    {
        await _dbContext.CombatLogs.AddAsync(log, cancellationToken).ConfigureAwait(false);
    }

    public async Task AddPairAsync(CombatLog first, CombatLog second, CancellationToken cancellationToken = default)
    {
        await _dbContext.CombatLogs.AddAsync(first, cancellationToken).ConfigureAwait(false);
        await _dbContext.CombatLogs.AddAsync(second, cancellationToken).ConfigureAwait(false);
    }

    public async Task<CombatLogDetailOutput?> GetByIdForOwnerAsync(
        Guid combatLogId,
        Guid ownerCharacterId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.CombatLogs
            .AsNoTracking()
            .Where(c => c.Id == combatLogId && c.CharacterId == ownerCharacterId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
            return null;

        return new CombatLogDetailOutput(
            entity.Id,
            entity.CombatType,
            entity.OpponentName,
            entity.MonsterId,
            entity.OpponentCharacterId,
            entity.Outcome,
            entity.IsAttacker,
            entity.TotalTurns,
            entity.Turns.Select(CombatTurnOutput.FromTurn).ToList(),
            entity.ExperienceGained,
            entity.GoldGained,
            entity.CreatedAt);
    }

    public async Task<PagedResult<CombatLogListItemOutput>> GetByCharacterIdAsync(
        Guid characterId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CombatLogs
            .AsNoTracking()
            .Where(c => c.CharacterId == characterId);

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CombatLogListItemOutput(
                c.Id,
                c.CombatType,
                c.OpponentName,
                c.Outcome,
                c.IsAttacker,
                c.TotalTurns,
                c.ExperienceGained,
                c.GoldGained,
                c.CreatedAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<CombatLogListItemOutput>(rows, page, pageSize, totalCount);
    }
}
