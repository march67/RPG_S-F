namespace BackBase.Application.Queries.CheckCharacterNameAvailability;

using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

public sealed class CheckCharacterNameAvailabilityQueryValidator
    : AbstractValidator<CheckCharacterNameAvailabilityQuery>
{
    public CheckCharacterNameAvailabilityQueryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(CharacterErrorMessages.NameRequired);

        RuleFor(x => x.Name)
            .Must(name =>
            {
                var length = name.Trim().Length;
                return length >= CharacterConstants.MinNameLength
                    && length <= CharacterConstants.MaxNameLength;
            })
            .WithMessage(CharacterErrorMessages.NameLengthInvalid)
            .When(x => !string.IsNullOrWhiteSpace(x.Name));
    }
}
