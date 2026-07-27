using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Commands.DeleteItem;

public sealed class DeleteItemCommandValidator : AbstractValidator<DeleteItemCommand>
{
    public DeleteItemCommandValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty().WithMessage(ItemErrorMessages.ItemIdRequired);
    }
}
