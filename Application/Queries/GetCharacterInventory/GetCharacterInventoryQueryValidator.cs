using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetCharacterInventory;

public sealed class GetCharacterInventoryQueryValidator : AbstractValidator<GetCharacterInventoryQuery>
{
    public GetCharacterInventoryQueryValidator()
    {
        RuleFor(x => x.CharacterId)
            .NotEmpty().WithMessage(CharacterErrorMessages.IdRequired);

        RuleFor(x => x.RequestingUserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
