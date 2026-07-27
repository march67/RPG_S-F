namespace BackBase.Application.Interfaces;

using BackBase.Application.DTOs.Output;

public interface IAdminPlayerReadRepository
{
    Task<PagedResult<AdminPlayerOutput>> GetPlayersAsync(
        int page,
        int pageSize,
        string? normalizedSearch,
        CancellationToken cancellationToken = default);
}
