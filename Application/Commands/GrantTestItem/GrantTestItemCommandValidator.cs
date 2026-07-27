using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.GrantTestItem;

public sealed class GrantTestItemCommandValidator : AbstractValidator<GrantTestItemCommand>
{
    public GrantTestItemCommandValidator()
    {
        RuleFor(x => x.CharacterId)
            .NotEmpty().WithMessage(CharacterErrorMessages.IdRequired);

        RuleFor(x => x.Rarity)
            .IsInEnum().WithMessage(ItemErrorMessages.InvalidRarity);

        RuleFor(x => x.Slot)
            .IsInEnum().WithMessage(ItemErrorMessages.InvalidSlot);
    }
}
