using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.CompleteQuest;

public sealed class CompleteQuestCommandValidator : AbstractValidator<CompleteQuestCommand>
{
    public CompleteQuestCommandValidator()
    {
        RuleFor(x => x.QuestId)
            .NotEmpty().WithMessage(QuestErrorMessages.QuestIdRequired);
    }
}
