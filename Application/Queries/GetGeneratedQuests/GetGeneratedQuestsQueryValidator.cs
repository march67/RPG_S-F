using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetGeneratedQuests;

public sealed class GetGeneratedQuestsQueryValidator : AbstractValidator<GetGeneratedQuestsQuery>
{
    public GetGeneratedQuestsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.Count)
            .InclusiveBetween(QuestRewardConstants.MinQuestsPerRequest, QuestRewardConstants.MaxQuestsPerRequest)
            .WithMessage(QuestErrorMessages.CountOutOfRange);
    }
}
