namespace BackBase.Application.Commands.CreateCharacter;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class CreateCharacterCommandValidator : AbstractValidator<CreateCharacterCommand>
{
    public CreateCharacterCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(CharacterErrorMessages.UserIdRequired);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(CharacterErrorMessages.NameRequired);

        RuleFor(x => x.Class)
            .IsInEnum().WithMessage(CharacterErrorMessages.InvalidClass);
    }
}
