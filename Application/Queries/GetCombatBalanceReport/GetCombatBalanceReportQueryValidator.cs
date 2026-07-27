using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using BackBase.Domain.Enums;
using FluentValidation;

namespace BackBase.Application.Queries.GetCombatBalanceReport;

public sealed class GetCombatBalanceReportQueryValidator : AbstractValidator<GetCombatBalanceReportQuery>
{
    private static readonly int RanksUpperBound = Enum.GetValues<QuestRank>().Length;

    public GetCombatBalanceReportQueryValidator()
    {
        RuleFor(x => x.Levels)
            .NotEmpty().WithMessage(CombatBalanceErrorMessages.LevelsRequired)
            .Must(levels => levels.Count <= CombatBalanceConstants.MaxLevelsPerRequest)
            .WithMessage(CombatBalanceErrorMessages.TooManyLevels);

        RuleForEach(x => x.Levels)
            .InclusiveBetween(CombatBalanceConstants.MinTestableLevel, CombatBalanceConstants.MaxTestableLevel)
            .WithMessage(CombatBalanceErrorMessages.LevelOutOfRange);

        RuleFor(x => x.Samples)
            .InclusiveBetween(CombatBalanceConstants.MinSamples, CombatBalanceConstants.MaxSamples)
            .WithMessage(CombatBalanceErrorMessages.SamplesOutOfRange);

        When(x => x.Ranks is not null, () =>
        {
            RuleFor(x => x.Ranks!)
                .Must(r => r.Count <= RanksUpperBound)
                .WithMessage(CombatBalanceErrorMessages.TooManyRanks);

            RuleForEach(x => x.Ranks!)
                .IsInEnum()
                .WithMessage(CombatBalanceErrorMessages.RankInvalid);
        });
    }
}
