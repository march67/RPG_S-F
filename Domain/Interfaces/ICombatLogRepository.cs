namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Entities;

public interface ICombatLogRepository
{
    Task AddAsync(CombatLog log, CancellationToken cancellationToken = default);
    Task AddPairAsync(CombatLog first, CombatLog second, CancellationToken cancellationToken = default);
}
