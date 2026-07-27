namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Entities;

public interface IItemRepository
{
    Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Item>> GetByCharacterIdAsync(
        Guid characterId,
        bool? equippedOnly = null,
        CancellationToken cancellationToken = default);
}
