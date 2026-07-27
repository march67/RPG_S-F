namespace BackBase.Application.Queries.GetLeaderboard;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetLeaderboardQueryValidator : AbstractValidator<GetLeaderboardQuery>
{
    public GetLeaderboardQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
