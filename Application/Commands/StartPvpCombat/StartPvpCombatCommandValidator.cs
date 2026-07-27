namespace BackBase.Application.Commands.StartPvpCombat;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class StartPvpCombatCommandValidator : AbstractValidator<StartPvpCombatCommand>
{
    public StartPvpCombatCommandValidator()
    {
        RuleFor(x => x.OpponentCharacterId)
            .NotEmpty().WithMessage(CombatErrorMessages.OpponentCharacterIdRequired);
    }
}
