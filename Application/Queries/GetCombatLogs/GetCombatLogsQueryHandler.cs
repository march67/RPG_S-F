namespace BackBase.Application.Queries.GetCombatLogs;

using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetCombatLogsQueryHandler : IRequestHandler<GetCombatLogsQuery, PagedResult<CombatLogListItemOutput>>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly ICombatLogReadRepository _combatLogReadRepository;

    public GetCombatLogsQueryHandler(
        ICharacterRepository characterRepository,
        ICombatLogReadRepository combatLogReadRepository)
    {
        _characterRepository = characterRepository;
        _combatLogReadRepository = combatLogReadRepository;
    }

    public async Task<PagedResult<CombatLogListItemOutput>> Handle(GetCombatLogsQuery request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository.GetByUserIdAsync(request.RequestingUserId, cancellationToken).ConfigureAwait(false);
        if (character is null)
            return new PagedResult<CombatLogListItemOutput>([], request.Page, request.PageSize, 0);

        return await _combatLogReadRepository
            .GetByCharacterIdAsync(character.Id, request.Page, request.PageSize, cancellationToken)
            .ConfigureAwait(false);
    }
}
