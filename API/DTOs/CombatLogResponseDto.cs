namespace BackBase.API.DTOs;

using BackBase.Application.DTOs.Output;

public sealed record CombatLogResponseDto(
    Guid Id,
    string CombatType,
    string OpponentName,
    string Outcome,
    bool IsAttacker,
    int TotalTurns,
    int ExperienceGained,
    int GoldGained,
    DateTime CreatedAt)
{
    public static CombatLogResponseDto FromOutput(CombatLogListItemOutput output) =>
        new(
            output.Id,
            output.CombatType.ToString(),
            output.OpponentName,
            output.Outcome.ToString(),
            output.IsAttacker,
            output.TotalTurns,
            output.ExperienceGained,
            output.GoldGained,
            output.CreatedAt);
}
