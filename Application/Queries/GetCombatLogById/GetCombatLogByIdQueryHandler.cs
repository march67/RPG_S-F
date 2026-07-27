namespace BackBase.Application.Queries.GetCombatLogById;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using BackBase.Domain.Interfaces;
using MediatR;

public sealed class GetCombatLogByIdQueryHandler : IRequestHandler<GetCombatLogByIdQuery, CombatLogDetailOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly ICombatLogReadRepository _combatLogReadRepository;

    public GetCombatLogByIdQueryHandler(
        ICharacterRepository characterRepository,
        ICombatLogReadRepository combatLogReadRepository)
    {
        _characterRepository = characterRepository;
        _combatLogReadRepository = combatLogReadRepository;
    }

    public async Task<CombatLogDetailOutput> Handle(GetCombatLogByIdQuery request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository.GetByUserIdAsync(request.RequestingUserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatLogErrorMessages.CombatLogNotFound);

        return await _combatLogReadRepository.GetByIdForOwnerAsync(request.CombatLogId, character.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatLogErrorMessages.CombatLogNotFound);
    }
}
