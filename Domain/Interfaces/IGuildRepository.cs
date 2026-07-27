namespace BackBase.Domain.Interfaces;

using BackBase.Domain.Entities;

public interface IGuildRepository
{
    Task<Guild?> GetByIdWithMembersAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guild?> GetByUserIdWithMembersAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);
    Task<bool> IsUserInAnyGuildAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsUserInGuildAsync(Guid userId, Guid guildId, CancellationToken cancellationToken = default);
    Task AddAsync(Guild guild, CancellationToken cancellationToken = default);
    void Remove(Guild guild);
}
