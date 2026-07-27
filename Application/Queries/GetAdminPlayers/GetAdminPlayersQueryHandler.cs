namespace BackBase.Application.Queries.GetAdminPlayers;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using MediatR;

public sealed class GetAdminPlayersQueryHandler : IRequestHandler<GetAdminPlayersQuery, PagedResult<AdminPlayerOutput>>
{
    private readonly IAdminPlayerReadRepository _adminPlayerReadRepository;

    public GetAdminPlayersQueryHandler(IAdminPlayerReadRepository adminPlayerReadRepository)
    {
        _adminPlayerReadRepository = adminPlayerReadRepository;
    }

    public async Task<PagedResult<AdminPlayerOutput>> Handle(GetAdminPlayersQuery request, CancellationToken cancellationToken)
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(request.Search)
            ? null
            : request.Search.Trim().ToUpperInvariant();

        return await _adminPlayerReadRepository
            .GetPlayersAsync(request.Page, request.PageSize, normalizedSearch, cancellationToken)
            .ConfigureAwait(false);
    }
}
