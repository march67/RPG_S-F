using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.SetTestLevel;

public sealed class SetTestLevelCommandValidator : AbstractValidator<SetTestLevelCommand>
{
    public SetTestLevelCommandValidator()
    {
        RuleFor(x => x.Level)
            .InclusiveBetween(1, CharacterConstants.MaxLevel).WithMessage(QuestErrorMessages.LevelOutOfRange);
    }
}
