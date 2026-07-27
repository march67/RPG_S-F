namespace BackBase.Application.Queries.GetMyCharacter;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetMyCharacterQueryValidator : AbstractValidator<GetMyCharacterQuery>
{
    public GetMyCharacterQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
