namespace BackBase.Application.Commands.StartSimulationCombat;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class StartSimulationCombatCommandHandler : IRequestHandler<StartSimulationCombatCommand, CombatOutput>
{
    private readonly IEnemyRepository _enemyRepository;
    private readonly IRandomSource _randomSource;

    public StartSimulationCombatCommandHandler(
        IEnemyRepository enemyRepository,
        IRandomSource randomSource)
    {
        _enemyRepository = enemyRepository;
        _randomSource = randomSource;
    }

    public async Task<CombatOutput> Handle(StartSimulationCombatCommand request, CancellationToken cancellationToken)
    {
        if (request.AttackerEnemyId == request.DefenderEnemyId)
        {
            throw new ConflictException(CombatErrorMessages.CannotSimulateSameEnemy);
        }

        var attacker = await _enemyRepository.GetByIdAsync(request.AttackerEnemyId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.AttackerEnemyNotFound);

        var defender = await _enemyRepository.GetByIdAsync(request.DefenderEnemyId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.DefenderEnemyNotFound);

        var attackerSnapshot = CombatantSnapshot.FromEnemy(attacker);
        var defenderSnapshot = CombatantSnapshot.FromEnemy(defender);

        var result = CombatEngine.Resolve(attackerSnapshot, defenderSnapshot, _randomSource);
        return CombatOutput.FromResult(result);
    }
}
