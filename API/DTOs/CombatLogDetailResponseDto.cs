namespace BackBase.API.DTOs;

using BackBase.Application.DTOs.Output;

public sealed record CombatLogDetailResponseDto(
    Guid Id,
    string CombatType,
    string OpponentName,
    Guid? MonsterId,
    Guid? OpponentCharacterId,
    string Outcome,
    bool IsAttacker,
    int TotalTurns,
    IReadOnlyList<CombatTurnResponseDto> Turns,
    int ExperienceGained,
    int GoldGained,
    DateTime CreatedAt)
{
    public static CombatLogDetailResponseDto FromOutput(CombatLogDetailOutput output) =>
        new(
            output.Id,
            output.CombatType.ToString(),
            output.OpponentName,
            output.MonsterId,
            output.OpponentCharacterId,
            output.Outcome.ToString(),
            output.IsAttacker,
            output.TotalTurns,
            output.Turns.Select(CombatTurnResponseDto.FromOutput).ToList(),
            output.ExperienceGained,
            output.GoldGained,
            output.CreatedAt);
}
