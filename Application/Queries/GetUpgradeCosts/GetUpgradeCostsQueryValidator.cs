using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetUpgradeCosts;

public sealed class GetUpgradeCostsQueryValidator : AbstractValidator<GetUpgradeCostsQuery>
{
    public GetUpgradeCostsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
