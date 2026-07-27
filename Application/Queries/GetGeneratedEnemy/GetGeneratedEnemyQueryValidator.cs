using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetGeneratedEnemy;

public sealed class GetGeneratedEnemyQueryValidator : AbstractValidator<GetGeneratedEnemyQuery>
{
    public GetGeneratedEnemyQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.Rank)
            .IsInEnum().WithMessage(QuestErrorMessages.InvalidRank);

        When(x => x.Level.HasValue, () =>
        {
            RuleFor(x => x.Level!.Value)
                .InclusiveBetween(1, CharacterConstants.MaxLevel)
                .WithMessage(QuestErrorMessages.LevelOutOfRange);
        });
    }
}
