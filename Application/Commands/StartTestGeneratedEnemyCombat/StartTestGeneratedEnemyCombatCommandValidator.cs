namespace BackBase.Application.Commands.StartTestGeneratedEnemyCombat;

using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

public sealed class StartTestGeneratedEnemyCombatCommandValidator : AbstractValidator<StartTestGeneratedEnemyCombatCommand>
{
    public StartTestGeneratedEnemyCombatCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.Rank)
            .IsInEnum().WithMessage(QuestErrorMessages.InvalidRank);

        RuleFor(x => x.Level)
            .InclusiveBetween(1, CharacterConstants.MaxLevel)
            .WithMessage(QuestErrorMessages.LevelOutOfRange);
    }
}
