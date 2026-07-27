namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Entities;
using BackBase.Domain.ValueObjects;

public interface ICharacterRepository
{
    Task<LeaderboardWindow?> GetEloLeaderboardWindowAsync(Guid callerUserId, int window, CancellationToken cancellationToken = default);
    Task<Character?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Character?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Character?> GetByIdWithQuestsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Character?> GetByUserIdWithQuestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Character?> GetByUserIdWithItemsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Character?> GetByUserIdWithItemsAndQuestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Character?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string normalizedName, CancellationToken cancellationToken = default);
    Task<Guid?> GetUserIdByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);
    Task AddAsync(Character character, CancellationToken cancellationToken = default);
    Task UpdateAsync(Character character, CancellationToken cancellationToken = default);
}
