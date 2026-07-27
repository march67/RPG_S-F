using BackBase.Application.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetItemById;

public sealed class GetItemByIdQueryValidator : AbstractValidator<GetItemByIdQuery>
{
    public GetItemByIdQueryValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty().WithMessage(ItemErrorMessages.ItemIdRequired);

        RuleFor(x => x.RequestingUserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);
    }
}
