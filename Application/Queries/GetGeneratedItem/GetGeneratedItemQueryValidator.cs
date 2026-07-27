using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

namespace BackBase.Application.Queries.GetGeneratedItem;

public sealed class GetGeneratedItemQueryValidator : AbstractValidator<GetGeneratedItemQuery>
{
    public GetGeneratedItemQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.CharacterClass)
            .IsInEnum().WithMessage(CharacterErrorMessages.InvalidClass);

        RuleFor(x => x.Rarity)
            .IsInEnum().WithMessage(ItemErrorMessages.InvalidRarity);

        RuleFor(x => x.Slot)
            .IsInEnum().WithMessage(ItemErrorMessages.InvalidSlot);

        When(x => x.Level.HasValue, () =>
        {
            RuleFor(x => x.Level!.Value)
                .InclusiveBetween(1, CharacterConstants.MaxLevel)
                .WithMessage(QuestErrorMessages.LevelOutOfRange);
        });
    }
}
