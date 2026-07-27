using BackBase.Application.DTOs.Output;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using BackBase.Domain.Services;
using MediatR;

namespace BackBase.Application.Queries.GetCombatBalanceReport;

public sealed class GetCombatBalanceReportQueryHandler
    : IRequestHandler<GetCombatBalanceReportQuery, CombatBalanceReportOutput>
{
    private static readonly IReadOnlyList<QuestRank> AllRanks = Enum.GetValues<QuestRank>();

    public Task<CombatBalanceReportOutput> Handle(
        GetCombatBalanceReportQuery request,
        CancellationToken cancellationToken)
    {
        var seed = request.Seed ?? CombatBalanceConstants.DefaultSeed;
        var ranks = request.Ranks is { Count: > 0 } provided ? provided : AllRanks;
        var report = CombatBalanceSimulator.Run(request.Levels, request.Samples, seed, ranks, cancellationToken);
        return Task.FromResult(CombatBalanceReportOutput.FromDomain(report));
    }
}
