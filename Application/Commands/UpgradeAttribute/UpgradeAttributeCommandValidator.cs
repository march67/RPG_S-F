using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.UpgradeAttribute;

public sealed class UpgradeAttributeCommandValidator : AbstractValidator<UpgradeAttributeCommand>
{
    public UpgradeAttributeCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.Stat)
            .IsInEnum().WithMessage(CharacterErrorMessages.InvalidAttribute)
            .OverridePropertyName("attribute");
    }
}
