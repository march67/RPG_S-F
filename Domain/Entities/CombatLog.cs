using BackBase.Domain.Common;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Entities;

public sealed class CombatLog : Entity
{
    public Guid CharacterId { get; private set; }
    public CombatType CombatType { get; private set; }
    public string OpponentName { get; private set; }
    public Guid? MonsterId { get; private set; }
    public Guid? OpponentCharacterId { get; private set; }
    public CombatLogOutcome Outcome { get; private set; }
    public bool IsAttacker { get; private set; }
    public int TotalTurns { get; private set; }
    public IReadOnlyList<CombatTurn> Turns { get; private set; }
    public int ExperienceGained { get; private set; }
    public int GoldGained { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private CombatLog()
    {
        OpponentName = string.Empty;
        Turns = new List<CombatTurn>();
    }

    public static CombatLog CreatePve(
        Guid characterId,
        Guid monsterId,
        string opponentName,
        CombatOutcome engineOutcome,
        IReadOnlyList<CombatTurn> turns,
        int experienceGained,
        int goldGained,
        DateTime createdAtUtc) =>
        CreatePveInternal(characterId, monsterId, opponentName, engineOutcome, turns, experienceGained, goldGained, createdAtUtc);

    public static CombatLog CreatePveAgainstGeneratedEnemy(
        Guid characterId,
        string opponentName,
        CombatOutcome engineOutcome,
        IReadOnlyList<CombatTurn> turns,
        int experienceGained,
        int goldGained,
        DateTime createdAtUtc) =>
        CreatePveInternal(characterId, null, opponentName, engineOutcome, turns, experienceGained, goldGained, createdAtUtc);

    private static CombatLog CreatePveInternal(
        Guid characterId,
        Guid? monsterId,
        string opponentName,
        CombatOutcome engineOutcome,
        IReadOnlyList<CombatTurn> turns,
        int experienceGained,
        int goldGained,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(opponentName))
            throw new DomainException(CombatLogDomainErrors.OpponentNameRequired);
        if (turns is null)
            throw new DomainException(CombatLogDomainErrors.TurnsRequired);

        return new CombatLog
        {
            Id = Guid.CreateVersion7(),
            CharacterId = characterId,
            CombatType = CombatType.Pve,
            OpponentName = opponentName,
            MonsterId = monsterId,
            OpponentCharacterId = null,
            Outcome = ResolveOutcome(engineOutcome, ownerIsAttacker: true),
            IsAttacker = true,
            TotalTurns = turns.Count,
            Turns = turns,
            ExperienceGained = experienceGained,
            GoldGained = goldGained,
            CreatedAt = createdAtUtc
        };
    }

    public static (CombatLog AttackerLog, CombatLog DefenderLog) CreatePvpPair(
        Guid attackerCharacterId,
        string attackerName,
        Guid defenderCharacterId,
        string defenderName,
        CombatOutcome engineOutcome,
        IReadOnlyList<CombatTurn> turns,
        int attackerExperienceGained,
        int attackerGoldGained,
        int defenderExperienceGained,
        int defenderGoldGained,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(attackerName) || string.IsNullOrWhiteSpace(defenderName))
            throw new DomainException(CombatLogDomainErrors.OpponentNameRequired);
        if (turns is null)
            throw new DomainException(CombatLogDomainErrors.TurnsRequired);

        var totalTurns = turns.Count;

        var attackerLog = new CombatLog
        {
            Id = Guid.CreateVersion7(),
            CharacterId = attackerCharacterId,
            CombatType = CombatType.Pvp,
            OpponentName = defenderName,
            MonsterId = null,
            OpponentCharacterId = defenderCharacterId,
            Outcome = ResolveOutcome(engineOutcome, ownerIsAttacker: true),
            IsAttacker = true,
            TotalTurns = totalTurns,
            Turns = turns,
            ExperienceGained = attackerExperienceGained,
            GoldGained = attackerGoldGained,
            CreatedAt = createdAtUtc
        };

        var defenderLog = new CombatLog
        {
            Id = Guid.CreateVersion7(),
            CharacterId = defenderCharacterId,
            CombatType = CombatType.Pvp,
            OpponentName = attackerName,
            MonsterId = null,
            OpponentCharacterId = attackerCharacterId,
            Outcome = ResolveOutcome(engineOutcome, ownerIsAttacker: false),
            IsAttacker = false,
            TotalTurns = totalTurns,
            Turns = turns,
            ExperienceGained = defenderExperienceGained,
            GoldGained = defenderGoldGained,
            CreatedAt = createdAtUtc
        };

        return (attackerLog, defenderLog);
    }

    private static CombatLogOutcome ResolveOutcome(CombatOutcome engineOutcome, bool ownerIsAttacker) => engineOutcome switch
    {
        CombatOutcome.AttackerWins => ownerIsAttacker ? CombatLogOutcome.Victory : CombatLogOutcome.Defeat,
        CombatOutcome.DefenderWins => ownerIsAttacker ? CombatLogOutcome.Defeat : CombatLogOutcome.Victory,
        CombatOutcome.Timeout => CombatLogOutcome.Draw,
        _ => throw new DomainException(CombatLogDomainErrors.UnknownOutcome)
    };
}
