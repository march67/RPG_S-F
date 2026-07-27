namespace BackBase.Application.Queries.GetUserProfile;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetUserProfileQueryValidator : AbstractValidator<GetUserProfileQuery>
{
    public GetUserProfileQueryValidator()
    {
        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage(ValidationMessages.UserIdRequired);
    }
}
