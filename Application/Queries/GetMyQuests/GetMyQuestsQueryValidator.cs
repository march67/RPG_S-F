namespace BackBase.Application.Queries.GetMyQuests;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetMyQuestsQueryValidator : AbstractValidator<GetMyQuestsQuery>
{
    public GetMyQuestsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
