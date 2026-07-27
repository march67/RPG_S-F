namespace BackBase.Application.Queries.GetGuildById;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetGuildByIdQueryValidator : AbstractValidator<GetGuildByIdQuery>
{
    public GetGuildByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(GuildErrorMessages.GuildIdRequired);
    }
}
