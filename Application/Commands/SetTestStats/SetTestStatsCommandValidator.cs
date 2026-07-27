using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.SetTestStats;

public sealed class SetTestStatsCommandValidator : AbstractValidator<SetTestStatsCommand>
{
    public SetTestStatsCommandValidator()
    {
        RuleFor(x => x.Strength)
            .GreaterThanOrEqualTo(1).WithMessage(CharacterErrorMessages.AttributeMustBePositive);

        RuleFor(x => x.Agility)
            .GreaterThanOrEqualTo(1).WithMessage(CharacterErrorMessages.AttributeMustBePositive);

        RuleFor(x => x.Intelligence)
            .GreaterThanOrEqualTo(1).WithMessage(CharacterErrorMessages.AttributeMustBePositive);

        RuleFor(x => x.CritChance)
            .GreaterThanOrEqualTo(1).WithMessage(CharacterErrorMessages.AttributeMustBePositive);
    }
}
