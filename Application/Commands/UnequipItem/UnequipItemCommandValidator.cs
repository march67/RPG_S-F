using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.UnequipItem;

public sealed class UnequipItemCommandValidator : AbstractValidator<UnequipItemCommand>
{
    public UnequipItemCommandValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty().WithMessage(ItemErrorMessages.ItemIdRequired);
    }
}
