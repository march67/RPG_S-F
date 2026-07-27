namespace BackBase.Application.Queries.GetCombatLogById;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetCombatLogByIdQueryValidator : AbstractValidator<GetCombatLogByIdQuery>
{
    public GetCombatLogByIdQueryValidator()
    {
        RuleFor(x => x.CombatLogId)
            .NotEmpty()
            .WithMessage(CombatLogErrorMessages.IdRequired);

        RuleFor(x => x.RequestingUserId)
            .NotEmpty()
            .WithMessage(CombatLogErrorMessages.UserIdRequired);
    }
}
