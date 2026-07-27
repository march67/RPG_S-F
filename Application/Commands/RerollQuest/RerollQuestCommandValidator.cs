using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.RerollQuest;

public sealed class RerollQuestCommandValidator : AbstractValidator<RerollQuestCommand>
{
    public RerollQuestCommandValidator()
    {
        RuleFor(x => x.QuestId)
            .NotEmpty().WithMessage(QuestErrorMessages.QuestIdRequired);
    }
}
