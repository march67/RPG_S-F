using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.EquipItem;

public sealed class EquipItemCommandValidator : AbstractValidator<EquipItemCommand>
{
    public EquipItemCommandValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty().WithMessage(ItemErrorMessages.ItemIdRequired);
    }
}
