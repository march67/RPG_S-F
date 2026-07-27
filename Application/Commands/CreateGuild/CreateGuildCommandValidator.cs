namespace BackBase.Application.Commands.CreateGuild;

using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

public sealed class CreateGuildCommandValidator : AbstractValidator<CreateGuildCommand>
{
    public CreateGuildCommandValidator()
    {
        RuleFor(x => x.FounderUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(GuildErrorMessages.NameRequired)
            .Length(GuildConstants.NameMinLength, GuildConstants.NameMaxLength)
                .WithMessage(GuildErrorMessages.NameLengthInvalid);

        RuleFor(x => x.Description)
            .MaximumLength(GuildConstants.DescriptionMaxLength)
                .WithMessage(GuildErrorMessages.DescriptionTooLong)
            .When(x => x.Description is not null);
    }
}
