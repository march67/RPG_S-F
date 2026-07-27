namespace BackBase.Application.Queries.GetMyProfile;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetMyProfileQueryValidator : AbstractValidator<GetMyProfileQuery>
{
    public GetMyProfileQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(ValidationMessages.UserIdRequired);
    }
}
