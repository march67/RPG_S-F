namespace BackBase.Application.Interfaces;

using BackBase.Application.DTOs.Output;

public interface ICombatLogReadRepository
{
    Task<CombatLogDetailOutput?> GetByIdForOwnerAsync(Guid combatLogId, Guid ownerCharacterId, CancellationToken cancellationToken = default);
    Task<PagedResult<CombatLogListItemOutput>> GetByCharacterIdAsync(Guid characterId, int page, int pageSize, CancellationToken cancellationToken = default);
}
