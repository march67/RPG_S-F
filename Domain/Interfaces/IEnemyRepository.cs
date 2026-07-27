namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Entities;

public interface IEnemyRepository
{
    Task<Enemy?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Enemy>> GetAllAsync(CancellationToken cancellationToken = default);
}
