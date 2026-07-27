namespace BackBase.Domain.ValueObjects;

public sealed record CombatBalanceReport(
    IReadOnlyList<RankBracketReport> RankBrackets);
