namespace BackBase.Application.Queries.GetCharacterById;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetCharacterByIdQueryValidator : AbstractValidator<GetCharacterByIdQuery>
{
    public GetCharacterByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(CharacterErrorMessages.IdRequired);

        RuleFor(x => x.RequestingUserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
