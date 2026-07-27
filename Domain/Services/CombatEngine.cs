using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Services;

public static class CombatEngine
{
    public static CombatResult Resolve(
        CombatantSnapshot attacker,
        CombatantSnapshot defender,
        IRandomSource rng)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(defender);
        ArgumentNullException.ThrowIfNull(rng);

        var (initiator, opponent) = ResolveInitiative(attacker, defender, rng);

        var initiatorHp = initiator.MaxHp;
        var opponentHp = opponent.MaxHp;
        var turns = new List<CombatTurn>(CombatConstants.MaxTurns);

        var currentAttackerIsInitiator = true;

        for (var turnNumber = 1; turnNumber <= CombatConstants.MaxTurns; turnNumber++)
        {
            var currentAttacker = currentAttackerIsInitiator ? initiator : opponent;
            var currentDefender = currentAttackerIsInitiator ? opponent : initiator;
            var currentAttackerHp = currentAttackerIsInitiator ? initiatorHp : opponentHp;
            var currentDefenderHp = currentAttackerIsInitiator ? opponentHp : initiatorHp;

            var (attackTurn, defenderHpAfterAttack) = ResolveStrike(
                currentAttacker,
                currentDefender,
                currentDefenderHp,
                turnNumber,
                CombatAction.Attack,
                rng);
            turns.Add(attackTurn);

            if (currentAttackerIsInitiator)
                opponentHp = defenderHpAfterAttack;
            else
                initiatorHp = defenderHpAfterAttack;

            if (defenderHpAfterAttack == 0)
            {
                return BuildKnockoutResult(currentAttacker, attacker, defender, turns);
            }

            if (ShouldTriggerRageStrike(currentAttacker, currentAttackerHp, attackTurn, turnNumber, rng))
            {
                var rageTurnNumber = turnNumber + 1;
                var (rageTurn, defenderHpAfterRage) = ResolveStrike(
                    currentAttacker,
                    currentDefender,
                    defenderHpAfterAttack,
                    rageTurnNumber,
                    CombatAction.RageStrike,
                    rng);
                turns.Add(rageTurn);

                if (currentAttackerIsInitiator)
                    opponentHp = defenderHpAfterRage;
                else
                    initiatorHp = defenderHpAfterRage;

                if (defenderHpAfterRage == 0)
                {
                    return BuildKnockoutResult(currentAttacker, attacker, defender, turns);
                }

                turnNumber = rageTurnNumber;
            }

            currentAttackerIsInitiator = !currentAttackerIsInitiator;
        }

        var attackerCurrentHp = initiator.Id == attacker.Id ? initiatorHp : opponentHp;
        var defenderCurrentHp = initiator.Id == defender.Id ? initiatorHp : opponentHp;
        var winner = ResolveTimeoutWinner(attackerCurrentHp, defenderCurrentHp, attacker, defender);

        return new CombatResult(
            CombatOutcome.Timeout,
            winner.Id,
            winner.Kind,
            attacker,
            defender,
            turns);
    }

    private static (CombatTurn turn, int newDefenderHp) ResolveStrike(
        CombatantSnapshot attacker,
        CombatantSnapshot defender,
        int defenderHp,
        int turnNumber,
        CombatAction intendedAction,
        IRandomSource rng)
    {
        var attackerPiercesArmor = attacker.ArmorPierceChancePercent > 0
                                   && rng.NextPercent() < attacker.ArmorPierceChancePercent;

        if (!attackerPiercesArmor && rng.NextPercent() < defender.DodgeChancePercent)
        {
            var dodgedTurn = new CombatTurn(
                turnNumber,
                attacker.Id,
                defender.Id,
                CombatAction.Dodged,
                Damage: 0,
                DefenderHpAfter: defenderHp,
                IsCritical: false);
            return (dodgedTurn, defenderHp);
        }

        var baseDamage = rng.NextInt(attacker.DamageRange.Min, attacker.DamageRange.Max);
        var isCrit = rng.NextPercent() < attacker.CritChancePercent;
        var damage = isCrit
            ? baseDamage * attacker.CritDamagePercent / GameMath.PercentScale
            : baseDamage;

        var attackerMainStat = attacker.AttributeValue(attacker.PrimaryAttribute);
        var defenderSameStat = defender.AttributeValue(attacker.PrimaryAttribute);
        damage = (int)((long)damage * attackerMainStat / (attackerMainStat + defenderSameStat));

        if (!attackerPiercesArmor)
            damage = damage * (GameMath.PercentScale - defender.ArmorPercent) / GameMath.PercentScale;

        var roundNumber = RoundNumberForTurn(turnNumber);
        damage = (int)(damage * RoundDamageEscalation(roundNumber));

        damage = Math.Max(CombatConstants.MinDamagePerStrike, damage);

        var newDefenderHp = Math.Max(0, defenderHp - damage);

        var turn = new CombatTurn(
            turnNumber,
            attacker.Id,
            defender.Id,
            intendedAction,
            damage,
            newDefenderHp,
            isCrit);
        return (turn, newDefenderHp);
    }

    private static int RoundNumberForTurn(int turnNumber) =>
        (turnNumber + 1) / CombatConstants.TurnsPerRound;

    private static double RoundDamageEscalation(int roundNumber) =>
        Math.Pow(CombatConstants.RoundDamageEscalationFactor, roundNumber - CombatConstants.FirstRoundNumber);

    private static bool ShouldTriggerRageStrike(
        CombatantSnapshot attacker,
        int attackerHp,
        CombatTurn lastTurn,
        int currentTurnNumber,
        IRandomSource rng)
    {
        if (attacker.Class != CharacterClass.Warrior)
            return false;
        var hpThreshold = attacker.MaxHp * CombatConstants.WarriorRageHpThresholdPercent / GameMath.PercentScale;
        if (attackerHp >= hpThreshold)
            return false;
        if (lastTurn.Action != CombatAction.Attack)
            return false;
        if (currentTurnNumber + 1 > CombatConstants.MaxTurns)
            return false;
        return rng.NextPercent() < CombatConstants.WarriorRageProcChancePercent;
    }

    private static (CombatantSnapshot initiator, CombatantSnapshot opponent) ResolveInitiative(
        CombatantSnapshot attacker,
        CombatantSnapshot defender,
        IRandomSource rng)
    {
        return rng.NextBool() ? (attacker, defender) : (defender, attacker);
    }

    private static CombatResult BuildKnockoutResult(
        CombatantSnapshot winner,
        CombatantSnapshot attacker,
        CombatantSnapshot defender,
        List<CombatTurn> turns)
    {
        var outcome = winner.Id == attacker.Id
            ? CombatOutcome.AttackerWins
            : CombatOutcome.DefenderWins;
        return new CombatResult(
            outcome,
            winner.Id,
            winner.Kind,
            attacker,
            defender,
            turns);
    }

    private static CombatantSnapshot ResolveTimeoutWinner(
        int attackerHp,
        int defenderHp,
        CombatantSnapshot attacker,
        CombatantSnapshot defender) =>
        defenderHp > attackerHp ? defender : attacker;
}
