namespace BackBase.Application.Queries.GetEnemyById;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetEnemyByIdQueryValidator : AbstractValidator<GetEnemyByIdQuery>
{
    public GetEnemyByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(EnemyErrorMessages.IdRequired);
    }
}
