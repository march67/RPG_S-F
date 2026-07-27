namespace BackBase.Application.Commands.StartPveCombat;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class StartPveCombatCommandValidator : AbstractValidator<StartPveCombatCommand>
{
    public StartPveCombatCommandValidator()
    {
        RuleFor(x => x.EnemyId)
            .NotEmpty().WithMessage(CombatErrorMessages.EnemyIdRequired);
    }
}
