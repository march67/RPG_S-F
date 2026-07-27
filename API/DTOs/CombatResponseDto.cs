using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;

namespace BackBase.API.DTOs;

public sealed record CombatResponseDto(
    CombatOutcome Outcome,
    Guid? WinnerId,
    CombatantKind? WinnerKind,
    CombatantSnapshotResponseDto Attacker,
    CombatantSnapshotResponseDto Defender,
    IReadOnlyList<CombatTurnResponseDto> Turns,
    int? AttackerEloDelta,
    int? AttackerNewElo,
    long XpGained,
    long GoldGained,
    DateTime? NextPvpCombatAvailableAt)
{
    public static CombatResponseDto FromOutput(CombatOutput output) =>
        new(output.Outcome,
            output.WinnerId,
            output.WinnerKind,
            CombatantSnapshotResponseDto.FromOutput(output.Attacker),
            CombatantSnapshotResponseDto.FromOutput(output.Defender),
            output.Turns.Select(CombatTurnResponseDto.FromOutput).ToList().AsReadOnly(),
            output.AttackerEloDelta,
            output.AttackerNewElo,
            output.XpGained,
            output.GoldGained,
            output.NextPvpCombatAvailableAt);
}
