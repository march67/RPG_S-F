using BackBase.Application.DTOs.Output;
using BackBase.Domain.Enums;
using MediatR;

namespace BackBase.Application.Queries.GetCombatBalanceReport;

public sealed record GetCombatBalanceReportQuery(
    IReadOnlyList<int> Levels,
    int Samples,
    int? Seed,
    IReadOnlyList<QuestRank>? Ranks) : IRequest<CombatBalanceReportOutput>;
