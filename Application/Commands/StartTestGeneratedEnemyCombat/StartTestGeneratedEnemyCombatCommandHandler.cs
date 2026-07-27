namespace BackBase.Application.Commands.StartTestGeneratedEnemyCombat;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class StartTestGeneratedEnemyCombatCommandHandler : IRequestHandler<StartTestGeneratedEnemyCombatCommand, CombatOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IRandomSource _randomSource;

    public StartTestGeneratedEnemyCombatCommandHandler(
        ICharacterRepository characterRepository,
        IRandomSource randomSource)
    {
        _characterRepository = characterRepository;
        _randomSource = randomSource;
    }

    public async Task<CombatOutput> Handle(StartTestGeneratedEnemyCombatCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository.GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.CharacterNotFound);

        var attacker = CombatantSnapshot.FromCharacter(character);
        var defender = EnemyLoadoutFactory.Build(request.Level, request.Rank, character.Class, _randomSource);

        var result = CombatEngine.Resolve(attacker, defender, _randomSource);
        return CombatOutput.FromResult(result);
    }
}
