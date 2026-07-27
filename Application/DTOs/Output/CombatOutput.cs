using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Application.DTOs.Output;

public sealed record CombatOutput(
    CombatOutcome Outcome,
    Guid? WinnerId,
    CombatantKind? WinnerKind,
    CombatantSnapshotOutput Attacker,
    CombatantSnapshotOutput Defender,
    IReadOnlyList<CombatTurnOutput> Turns,
    int? AttackerEloDelta,
    int? AttackerNewElo,
    long XpGained,
    long GoldGained,
    DateTime? NextPvpCombatAvailableAt,
    Guid? CombatLogId)
{
    public static CombatOutput FromResult(CombatResult result) =>
        FromResult(result, null, null, 0L, 0L, null, null);

    public static CombatOutput FromPve(CombatResult result, Guid combatLogId) =>
        FromResult(result, null, null, 0L, 0L, null, combatLogId);

    public static CombatOutput FromResult(
        CombatResult result,
        int? attackerEloDelta,
        int? attackerNewElo,
        long xpGained,
        long goldGained,
        DateTime? nextPvpCombatAvailableAt,
        Guid? combatLogId = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new CombatOutput(
            result.Outcome,
            result.WinnerId,
            result.WinnerKind,
            CombatantSnapshotOutput.FromSnapshot(result.Attacker),
            CombatantSnapshotOutput.FromSnapshot(result.Defender),
            result.Turns.Select(CombatTurnOutput.FromTurn).ToList().AsReadOnly(),
            attackerEloDelta,
            attackerNewElo,
            xpGained,
            goldGained,
            nextPvpCombatAvailableAt,
            combatLogId);
    }
}
