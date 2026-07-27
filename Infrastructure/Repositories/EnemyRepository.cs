namespace BackBase.Infrastructure.Repositories;

using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class EnemyRepository : IEnemyRepository
{
    private readonly AppDbContext _dbContext;

    public EnemyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Enemy?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Enemies
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Enemy>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Enemies
            .AsNoTracking()
            .OrderBy(e => e.Level)
            .ThenBy(e => e.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
