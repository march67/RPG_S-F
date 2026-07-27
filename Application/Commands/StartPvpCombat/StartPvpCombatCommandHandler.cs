namespace BackBase.Application.Commands.StartPvpCombat;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.Services;
using BackBase.Domain.ValueObjects;
using MediatR;

public sealed class StartPvpCombatCommandHandler : IRequestHandler<StartPvpCombatCommand, CombatOutput>
{
    private readonly ICharacterRepository _characterRepository;
    private readonly IRandomSource _randomSource;
    private readonly ICombatLogRepository _combatLogRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StartPvpCombatCommandHandler(
        ICharacterRepository characterRepository,
        IRandomSource randomSource,
        ICombatLogRepository combatLogRepository,
        IUnitOfWork unitOfWork)
    {
        _characterRepository = characterRepository;
        _randomSource = randomSource;
        _combatLogRepository = combatLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CombatOutput> Handle(StartPvpCombatCommand request, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var attacker = await _characterRepository.GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.CharacterNotFound);

        if (attacker.Id == request.OpponentCharacterId)
        {
            throw new ConflictException(CombatErrorMessages.CannotFightYourself);
        }

        if (!attacker.CanStartPvpCombat(utcNow))
        {
            throw new PvpCooldownException(attacker.PvpCooldownRemaining(utcNow));
        }

        var defender = await _characterRepository.GetByIdWithItemsAsync(request.OpponentCharacterId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CombatErrorMessages.OpponentCharacterNotFound);

        var attackerSnapshot = CombatantSnapshot.FromCharacter(attacker);
        var defenderSnapshot = CombatantSnapshot.FromCharacter(defender);

        var result = CombatEngine.Resolve(attackerSnapshot, defenderSnapshot, _randomSource);

        Character? winner = result.Outcome switch
        {
            CombatOutcome.AttackerWins => attacker,
            CombatOutcome.DefenderWins => defender,
            _ => null
        };

        var attackerEloDelta = 0;
        if (winner is not null)
        {
            var loser = winner == attacker ? defender : attacker;
            var points = EloCalculator.RatingExchange(winner.Elo, loser.Elo);
            var attackerBefore = attacker.Elo;

            winner.ApplyEloChange(points);
            loser.ApplyEloChange(-points);

            attackerEloDelta = attacker.Elo - attackerBefore;
        }

        attacker.RegisterPvpCombat(utcNow);

        long xpGained = 0, goldGained = 0;
        if (result.Outcome == CombatOutcome.AttackerWins && attacker.TryConsumeRewardedPvpWin(utcNow))
        {
            var reward = PvpRewardCalculator.ForAttackerLevel(attacker.Level);
            if (reward.Xp > 0) { attacker.AddExperience(reward.Xp); xpGained = reward.Xp; }
            if (reward.Gold > 0) { attacker.AddGold(reward.Gold); goldGained = reward.Gold; }
        }

        var (attackerLog, defenderLog) = CombatLog.CreatePvpPair(
            attacker.Id,
            attackerSnapshot.Name,
            defender.Id,
            defenderSnapshot.Name,
            result.Outcome,
            result.Turns,
            attackerExperienceGained: (int)xpGained,
            attackerGoldGained: (int)goldGained,
            defenderExperienceGained: 0,
            defenderGoldGained: 0,
            utcNow);
        await _combatLogRepository.AddPairAsync(attackerLog, defenderLog, cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var nextPvpAvailableAt = utcNow + PvpConstants.PvpCombatCooldown;

        return CombatOutput.FromResult(result, attackerEloDelta, attacker.Elo, xpGained, goldGained, nextPvpAvailableAt, attackerLog.Id);
    }
}
