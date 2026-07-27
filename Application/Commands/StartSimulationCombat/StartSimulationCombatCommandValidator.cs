namespace BackBase.Application.Commands.StartSimulationCombat;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class StartSimulationCombatCommandValidator : AbstractValidator<StartSimulationCombatCommand>
{
    public StartSimulationCombatCommandValidator()
    {
        RuleFor(x => x.AttackerEnemyId)
            .NotEmpty().WithMessage(CombatErrorMessages.AttackerEnemyIdRequired);

        RuleFor(x => x.DefenderEnemyId)
            .NotEmpty().WithMessage(CombatErrorMessages.DefenderEnemyIdRequired);
    }
}
