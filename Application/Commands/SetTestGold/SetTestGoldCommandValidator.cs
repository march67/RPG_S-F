using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.SetTestGold;

public sealed class SetTestGoldCommandValidator : AbstractValidator<SetTestGoldCommand>
{
    public SetTestGoldCommandValidator()
    {
        RuleFor(x => x.Gold)
            .GreaterThanOrEqualTo(0).WithMessage(CharacterErrorMessages.GoldMustBeNonNegative);
    }
}
