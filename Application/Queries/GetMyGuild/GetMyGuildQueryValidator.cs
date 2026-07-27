namespace BackBase.Application.Queries.GetMyGuild;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetMyGuildQueryValidator : AbstractValidator<GetMyGuildQuery>
{
    public GetMyGuildQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);
    }
}
