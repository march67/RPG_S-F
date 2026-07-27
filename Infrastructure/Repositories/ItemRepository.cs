namespace BackBase.Infrastructure.Repositories;

using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class ItemRepository : IItemRepository
{
    private readonly AppDbContext _dbContext;

    public ItemRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Item>> GetByCharacterIdAsync(
        Guid characterId,
        bool? equippedOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Items
            .AsNoTracking()
            .Where(i => i.CharacterId == characterId);

        if (equippedOnly.HasValue)
            query = query.Where(i => i.IsEquipped == equippedOnly.Value);

        return await query
            .OrderBy(i => i.Slot)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
