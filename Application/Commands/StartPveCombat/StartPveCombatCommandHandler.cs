namespace BackBase.Application.Commands.StartPveCombat;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Entities;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class StartPveCombatCommandHandler : IRequestHandler<StartPveCombatCommand, CombatOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IEnemyRepository _enemyRepository;
    private readonly IRandomSource _randomSource;
    private readonly ICombatLogRepository _combatLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StartPveCombatCommandHandler(
        ICharacterRepository characterRepository,
        IEnemyRepository enemyRepository,
        IRandomSource randomSource,
        ICombatLogRepository combatLogRepository,
        IUnitOfWork unitOfWork)
    {
        _characterRepository = characterRepository;
        _enemyRepository = enemyRepository;
        _randomSource = randomSource;
        _combatLogRepository = combatLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CombatOutput> Handle(StartPveCombatCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository.GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.CharacterNotFound);

        var enemy = await _enemyRepository.GetByIdAsync(request.EnemyId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.EnemyNotFound);

        var attackerSnapshot = CombatantSnapshot.FromCharacter(character);
        var defenderSnapshot = CombatantSnapshot.FromEnemy(enemy);

        var result = CombatEngine.Resolve(attackerSnapshot, defenderSnapshot, _randomSource);

        var log = CombatLog.CreatePve(
            character.Id,
            enemy.Id,
            defenderSnapshot.Name,
            result.Outcome,
            result.Turns,
            experienceGained: 0,
            goldGained: 0,
            DateTime.UtcNow);
        await _combatLogRepository.AddAsync(log, cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CombatOutput.FromPve(result, log.Id);
    }
}
